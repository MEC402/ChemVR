using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Task 9 of the Physical &amp; Chemical Changes module (Collect the reagents): bring one bottle of each reagent
/// (K2CR2O4, NAOH, H2SO4; any copy of each counts) to the MIXING station. Finishes once one of each is set down (not held) within
/// <see cref="maxDistance"/> metres (horizontally) of the Station2_MIXING anchor.
/// </summary>
public class Collect_Reagents_CC : TaskStep
{
    [SerializeField] string stationName = "Station2_MIXING";
    [SerializeField] string[] bottleNames = { "K2CR2O4", "NAOH", "H2SO4" };
    [SerializeField] float maxDistance = 2.5f;
    [SerializeField] float settleSeconds = 0.5f;

    Transform station;
    List<Transform>[] candidates;   // every bottle of each reagent type (the originals and their copies)
    HashSet<Transform> heldBottles = new HashSet<Transform>();
    float insideTime;
    float nextLog;
    float nextRefresh;

    protected override void SetTaskStepState(string state) { }

    void OnEnable()
    {
        candidates = new List<Transform>[bottleNames.Length];
        for (int i = 0; i < candidates.Length; i++) candidates[i] = new List<Transform>();
        nextRefresh = 0f;
        GameEventsManager.instance.webGLEvents.OnObjectGrabbed += OnGrabbed;
        GameEventsManager.instance.webGLEvents.OnObjectReleased += OnReleased;
    }

    void OnDisable()
    {
        GameEventsManager.instance.webGLEvents.OnObjectGrabbed -= OnGrabbed;
        GameEventsManager.instance.webGLEvents.OnObjectReleased -= OnReleased;
    }

    // The trays hold several copies of each reagent ("H2SO4", "H2SO4 (2)", ...); any one of them satisfies the task.
    static bool IsBottleOfType(string objName, string typeName)
    {
        if (string.Equals(objName, typeName, System.StringComparison.OrdinalIgnoreCase)) return true;
        return objName.StartsWith(typeName + " (", System.StringComparison.OrdinalIgnoreCase);
    }

    void RefreshCandidates()
    {
        for (int i = 0; i < candidates.Length; i++) candidates[i].Clear();
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            for (int i = 0; i < bottleNames.Length; i++)
                if (IsBottleOfType(t.name, bottleNames[i])) candidates[i].Add(t);
    }

    bool IsHeld(Transform bottle) { return heldBottles.Contains(bottle); }

    void SetHeld(GameObject obj, bool value)
    {
        if (candidates == null) return;
        foreach (var list in candidates)
            foreach (var b in list)
                if (b != null && (obj == b.gameObject || obj.transform.IsChildOf(b)))
                {
                    if (value) heldBottles.Add(b); else heldBottles.Remove(b);
                }
    }
    void OnGrabbed(GameObject obj) { SetHeld(obj, true); }
    void OnReleased(GameObject obj) { SetHeld(obj, false); }

    static Transform FindByName(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) return go.transform;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (string.Equals(t.name, name, System.StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    static Vector3 Center(Transform t)
    {
        var rends = t.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return t.position;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b.center;
    }

    void Update()
    {
        if (station == null) station = FindByName(stationName);
        if (station == null) return;
        if (Time.time >= nextRefresh) { nextRefresh = Time.time + 1f; RefreshCandidates(); }

        bool all = true;
        string status = "";
        for (int i = 0; i < bottleNames.Length; i++)
        {
            // satisfied when ANY bottle of this type is set down (not held) near the station
            bool ok = false;
            float best = float.MaxValue;
            foreach (var b in candidates[i])
            {
                if (b == null) continue;
                Vector3 d = Center(b) - station.position;
                d.y = 0f;
                best = Mathf.Min(best, d.magnitude);
                if (!IsHeld(b) && d.magnitude <= maxDistance) { ok = true; break; }
            }
            status += bottleNames[i] + ": " + (candidates[i].Count == 0 ? "not found" : best.ToString("F2") + " m") + ", ok=" + ok + "; ";
            if (!ok) all = false;
        }

        if (Time.time >= nextLog)
        {
            nextLog = Time.time + 2f;
            Debug.Log("[Collect_Reagents_CC] (need one of each <= " + maxDistance + " m from " + stationName + ") " + status);
        }

        if (all) insideTime += Time.deltaTime; else insideTime = 0f;
        if (insideTime >= settleSeconds)
        {
            enabled = false;
            FinishTaskStep();
        }
    }
}
