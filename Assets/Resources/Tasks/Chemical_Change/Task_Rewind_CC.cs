using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// WebGL / desktop, Module 3: the K key goes back to the previous task. The lab is remembered as each task
/// begins (movable objects, liquids, droppers, tube labels and PPE); K puts that back and restarts the task.
/// Pressing K again goes back further. Creates itself, so no scene wiring is needed.
/// </summary>
public class Task_Rewind_CC : MonoBehaviour
{
    const string TaskId = "Chemical_Change_Task";

    // Per task index, the actions that put the lab back the way it was when that task began.
    readonly Dictionary<int, List<Action>> snapshots = new Dictionary<int, List<Action>>();
    // Where each carried object was before it was picked up.
    readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> grabPose = new Dictionary<Transform, (Vector3, Quaternion)>();
    readonly Dictionary<Transform, Transform> restingParent = new Dictionary<Transform, Transform>();

    TaskManager tasks;
    WebGLGrab player;
    Chemical_Change_Overview overview;
    bool busy = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // VR scenes have no WebGLGrab; there the left thumbstick keeps its own meaning.
        if (FindAnyObjectByType<Chemical_Change_Overview>() != null && FindAnyObjectByType<WebGLGrab>() != null)
            new GameObject(nameof(Task_Rewind_CC)).AddComponent<Task_Rewind_CC>();
    }

    IEnumerator Start()
    {
        tasks = FindAnyObjectByType<TaskManager>();
        player = FindAnyObjectByType<WebGLGrab>();
        overview = FindAnyObjectByType<Chemical_Change_Overview>();
        // WebGLInput reports K as the left thumbstick click.
        GameEventsManager.instance.inputEvents.onLThumbstickClicked += OnResetKey;
        GameEventsManager.instance.taskEvents.onAdvanceTask += OnAdvance;
        GameEventsManager.instance.webGLEvents.OnObjectGrabbed += OnGrabbed;
        GameEventsManager.instance.webGLEvents.OnObjectReleased += OnReleased;
        yield return null; // let every container run Start before the first snapshot
        Capture();
        busy = false;
    }

    void OnDestroy()
    {
        if (GameEventsManager.instance == null) return;
        GameEventsManager.instance.inputEvents.onLThumbstickClicked -= OnResetKey;
        GameEventsManager.instance.taskEvents.onAdvanceTask -= OnAdvance;
        GameEventsManager.instance.webGLEvents.OnObjectGrabbed -= OnGrabbed;
        GameEventsManager.instance.webGLEvents.OnObjectReleased -= OnReleased;
    }

    // Raised after WebGLGrab has parented the object to the hand but before it has moved.
    void OnGrabbed(GameObject obj) => grabPose[obj.transform] = (obj.transform.position, obj.transform.rotation);

    void OnReleased(GameObject obj) => grabPose.Remove(obj.transform);

    void OnAdvance(string id)
    {
        if (id == TaskId && isActiveAndEnabled) StartCoroutine(CaptureNextFrame());
    }

    IEnumerator CaptureNextFrame()
    {
        yield return null;
        Capture();
    }

    void Capture()
    {
        int step = tasks.GetCurrentStepIndex(TaskId);
        if (snapshots.ContainsKey(step)) return;
        var snapshot = TakeSnapshot();
        // A task that completed the instant it began shares the state of the one after it.
        for (int i = step; i >= 0 && !snapshots.ContainsKey(i); i--) snapshots[i] = snapshot;
    }

    void OnResetKey(InputAction.CallbackContext context)
    {
        if (!busy && Time.timeScale != 0f) GoBack(); // not while paused
    }

    public void GoBack()
    {
        int current = tasks.GetCurrentStepIndex(TaskId);
        int target = Mathf.Max(current - 1, 0);
        if (!snapshots.TryGetValue(target, out var snapshot)) return;
        busy = true;
        StopAllCoroutines();

        // Cancel the step first so that dropping a held object cannot complete it.
        foreach (var step in tasks.GetComponentsInChildren<TaskStep>()) step.Cancel();
        player.ForceReleaseObject();
        grabPose.Clear();

        foreach (var restore in snapshot) restore();
        Physics.SyncTransforms();

        for (int i = target + 1; snapshots.Remove(i); i++) { }
        tasks.RewindTo(TaskId, target);
        overview.GoToStep(target);
        Debug.Log("[Task_Rewind_CC] went back from task index " + current + " to " + target);
        busy = false;
    }

    List<Action> TakeSnapshot()
    {
        var restore = new List<Action>();

        // Movable things: everything with a Rigidbody and its children, plus the PPE on the rack.
        var movable = new HashSet<Transform>();
        foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!body.transform.IsChildOf(player.transform) || IsCarried(body.transform))
                foreach (var t in body.GetComponentsInChildren<Transform>(true)) movable.Add(t);
        foreach (var coat in FindObjectsByType<WearCoat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (coat.itemToWear != null) movable.Add(coat.itemToWear.transform);
        foreach (var goggles in FindObjectsByType<WearGoggles>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (goggles.itemToWear != null) movable.Add(goggles.itemToWear.transform);

        var ordered = new List<Transform>(movable);
        ordered.Sort((a, b) => Depth(a).CompareTo(Depth(b))); // parents are restored before their children
        foreach (var t in ordered) restore.Add(CaptureTransform(t));

        foreach (var c in FindObjectsByType<ChemContainer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var fluid = c.GetChemFluid();
            if (fluid == null) continue;
            var chems = Array.ConvertAll(fluid.GetChemArray(), x => new Chem(x.type, x.volume));
            float volume = c.currentVolume;
            var container = c;
            restore.Add(() =>
            {
                container.SetChem(new ChemFluid(chems));
                container.currentVolume = volume;
                if (container.pourEffect != null) container.pourEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            });
        }

        foreach (var p in FindObjectsByType<PipetteFunctions>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            restore.Add(p.CaptureContents());

        foreach (var l in FindObjectsByType<TubeLabel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var label = l;
            bool labeled = l.IsLabeled;
            restore.Add(() => { if (labeled) label.Reveal(); else label.Hide(); });
        }

        // Hands (gloves change their look) and worn PPE.
        foreach (var r in player.GetComponentsInChildren<Renderer>(true))
        {
            if (IsCarried(r.transform)) continue;
            var renderer = r;
            var materials = r.sharedMaterials;
            restore.Add(() => { if (renderer != null) renderer.sharedMaterials = materials; });
        }
        bool wearingCoat = WearCoat.IsWearing(), wearingGoggles = WearGoggles.IsWearing();
        bool gloves = ActiveItemsCanvas.Instance != null && ActiveItemsCanvas.Instance.isWearingGloves;
        restore.Add(() =>
        {
            WearCoat.SetWearing(wearingCoat);
            WearGoggles.SetWearing(wearingGoggles);
            if (ActiveItemsCanvas.Instance != null) ActiveItemsCanvas.Instance.SetWearingGloves(gloves);
        });
        return restore;
    }

    bool IsCarried(Transform t)
    {
        foreach (var held in grabPose.Keys)
            if (held != null && t.IsChildOf(held)) return true;
        return false;
    }

    static int Depth(Transform t)
    {
        int d = 0;
        for (; t.parent != null; t = t.parent) d++;
        return d;
    }

    Action CaptureTransform(Transform t)
    {
        var parent = t.parent;
        Vector3 position = t.position, localPosition = t.localPosition, scale = t.localScale;
        Quaternion rotation = t.rotation, localRotation = t.localRotation;
        bool active = t.gameObject.activeSelf;
        var body = t.GetComponent<Rigidbody>();
        bool kinematic = body != null && body.isKinematic, gravity = body != null && body.useGravity;

        if (grabPose.TryGetValue(t, out var rest))
        {
            // Save a carried object as it was before being picked up.
            position = rest.pos;
            rotation = rest.rot;
            restingParent.TryGetValue(t, out parent);
            kinematic = false;
        }
        else restingParent[t] = parent;

        return () =>
        {
            if (t == null) return;
            if (t.parent != parent) t.SetParent(parent, true);
            t.localScale = scale;
            if (body != null) t.SetPositionAndRotation(position, rotation);
            else
            {
                t.localPosition = localPosition;
                t.localRotation = localRotation;
            }
            t.gameObject.SetActive(active);
            if (body == null) return;
            body.isKinematic = kinematic;
            body.useGravity = gravity;
            if (kinematic) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        };
    }
}
