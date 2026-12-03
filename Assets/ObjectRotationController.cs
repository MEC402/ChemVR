using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.AffordanceSystem.Receiver.Primitives;

public class ObjectRotationController : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] WebGLInput inputScript;
    [SerializeField] Camera playerCamera; // Reference to the camera for relative rotation

    [HideInInspector] public Transform objectToRotate;
    [HideInInspector] public string objectToRotateName;
    public Transform myLocalRotateObj;
    public TrackedObject currentlyTrackedObject = null;

    [Header("Rotation Settings")]
    [SerializeField] float rotationSpeed = 100f;
    static bool isFlip = false;

    Transform flippedObject;
    Quaternion rotationBeforeFlip;
    /// <summary>How far above the hold point a flipped object is carried (metres).</summary>
    public float FlipLift { get; private set; }
    #endregion

    #region Unity Methods
    private void Update()
    {
        HandleObjectRotation();
        if (Input.GetKeyDown(KeyCode.T) && objectToRotate != null)
        {
            // Anything we pour from by tipping gets the same upside-down flip.
            if (objectToRotate.TryGetComponent(out ChemContainer container) && !container.UsesPourActivator)
                ToggleFlip(objectToRotate);
            else if (currentlyTrackedObject != null)
                TrackedObjectRotation();
            else
                TRotation();

        }
    }
    #endregion

    #region Custom Methods
    public static bool IsRunningOnWebGL()
    {
        return Application.platform == RuntimePlatform.WebGLPlayer;
    }


    public void ReceiveHeldObject(Transform obj)
    {
        myLocalRotateObj = obj;
        Debug.Log("Got object: " + obj.name);
        objectToRotateName = obj.name;
        // now you can store it and rotate as needed
        if (obj.TryGetComponent<TrackedObject>(out TrackedObject objectToTrackComponent))
        {
            currentlyTrackedObject = objectToTrackComponent;
        }
        else
            currentlyTrackedObject = null;

    }

    /// <summary>
    /// Turns the held container upside down to pour; the next call puts it back as it was.
    /// </summary>
    public void ToggleFlip(Transform held)
    {
        if (flippedObject == held)
        {
            held.localRotation = rotationBeforeFlip;
            flippedObject = null;
            FlipLift = 0f;
            return;
        }

        rotationBeforeFlip = held.localRotation;
        flippedObject = held;

        // The object turns about its own origin, often its base, so lift it to keep its middle in place.
        float before = CenterHeight(held);
        held.Rotate(playerCamera.transform.right, 180f, Space.World);
        FlipLift = before - CenterHeight(held);
    }

    /// <summary>Turns a flipped object back, so letting go does not drop it upside down.</summary>
    public bool Unflip(Transform held)
    {
        if (held == null || flippedObject != held) return false;
        ToggleFlip(held);
        return true;
    }

    /// <summary>Forgets any flip. Called when the held object changes.</summary>
    public void ClearFlip()
    {
        flippedObject = null;
        FlipLift = 0f;
    }

    // Height of the middle of the visible model relative to the object's origin.
    private static float CenterHeight(Transform obj)
    {
        MeshRenderer[] renderers = obj.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return 0f;
        Bounds bounds = renderers[0].bounds;
        foreach (MeshRenderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds.center.y - obj.position.y;
    }

    public bool TRotation()
    {
        bool aresult = false;
        if (objectToRotateName.ToLower().Contains("beaker"))
        /*        write an if statement to check to see if WebGLInput  public bool isInteracting = true; if true && the obj has a chem container script, then rotate around X or Z axis
                WebGlGrab heldObject = hit.collider.transform; stores the game obj being held.can we use this to ref the collider?
                in WebGL Grab there is also bool isHoldingObject = false; incase the WebGLInput wont work.
                sink rotate on Y to 270 (add 90 to Y)
                DI rotate on X to 0 from -90
                flask/soap rotate on X to -90 from 0
                Grad Cylinder X to -180 from -90
                beaker z to 90 from 0
                copper sulfate x to 0 from -90

                add 90 to y : sink
                add 90 to Z : beaker
                substract 90 (add -90) to X : DI rotate, flask, grad cylinder, copper sulfate*/

        {
            Debug.Log("add 90 to z axis");

            /*             Vector3 rot = myLocalRotateObj.localEulerAngles;   // current rotation (x, y, z)
                        rot.z += 90f;                           // add to X (10� for example)
                        myLocalRotateObj.localEulerAngles = rot;           // apply it back */
            myLocalRotateObj.localRotation = Quaternion.Euler(90f, 0f, 0f);
            aresult = true;
            return aresult;

        }
        if (objectToRotateName.ToLower().Contains("solid"))
        {
            Debug.Log("add -90 to x axis");

            /*             Vector3 rot = myLocalRotateObj.localEulerAngles;   // current rotation (x, y, z)
                        rot.x = -90f;                           // add to X (10� for example)
                        //rot.y = -90f;                           // add to X (10� for example)
                        rot.z = -90f;                           // add to X (10� for example)
                        myLocalRotateObj.localEulerAngles = rot;           // apply it back */
            myLocalRotateObj.localRotation = Quaternion.Euler(-180f, 0f, 0f);
            aresult = true;
            return aresult;
        }

        if (objectToRotateName.ToLower().Contains("flask")
         || objectToRotateName.ToLower().Contains("soap")
             || objectToRotateName.ToLower().Contains("graduated")
         || objectToRotateName.ToLower().Contains("di"))
        {
            Debug.Log("add -90 to x axis");

            /*             Vector3 rot = myLocalRotateObj.localEulerAngles;   // current rotation (x, y, z)
                        rot.x -= 90f;                           // add to X (10� for example)
                        myLocalRotateObj.localEulerAngles = rot;           // apply it back */
            myLocalRotateObj.localRotation = Quaternion.Euler(-180f, 0f, 0f);
            aresult = true;
        }
        if (objectToRotateName.ToLower().Contains("sink")) //This kinda does nothing because you don't grab the sink handles in Web anymore you just click on them so I have not adjusted it. -Zack
        {
            Debug.Log("add 90 to y axis");

            Vector3 rot = myLocalRotateObj.localEulerAngles;   // current rotation (x, y, z)
            rot.y += 90f;                           // add to X (10� for example)
            myLocalRotateObj.localEulerAngles = rot;           // apply it back
            aresult = true;
        }
        return aresult;
    }

    public bool TrackedObjectRotation()
    {
        bool tResult = false;
        if (currentlyTrackedObject != null)
        {
            if (!currentlyTrackedObject.GetIsRotated())
            {
                if (objectToRotateName.ToLower().Contains("sink"))
                {
                    Debug.Log("Set rotation to (90, 0, 0)");

                    myLocalRotateObj.localEulerAngles = new Vector3(0f, -30f, 100f);
                    tResult = true;
                }
                if (objectToRotateName.ToLower().Contains("beaker"))
                {

                    myLocalRotateObj.localEulerAngles = new Vector3(0f, -40f, 120f);
                    tResult = true;
                }

                if (objectToRotateName.ToLower().Contains("solid") ||
                    objectToRotateName.ToLower().Contains("flask") ||
                    objectToRotateName.ToLower().Contains("soap") ||
                    objectToRotateName.ToLower().Contains("graduated"))
                {
                    Debug.Log("Set rotation to (-180, 0, 0)");

                    myLocalRotateObj.localEulerAngles = new Vector3(50f, 210f, -120f);
                    tResult = true;
                }
                if (objectToRotateName.ToLower().Contains("di"))
                {
                    myLocalRotateObj.localEulerAngles = new Vector3(0f, -50f, 6f);
                    tResult = true;
                }
                if (objectToRotateName.ToLower().Contains("boat"))
                {
                    Debug.Log("Set rotation to (0, 180, 35)");

                    myLocalRotateObj.localEulerAngles = new Vector3(0f, 115f, 35f);
                }
                if (objectToRotateName.ToLower().Contains("pipette") && !objectToRotateName.ToLower().Contains("bulb"))//The following logic needs to happen ONLY for the pipettes, and NOT the pipette bulbs.
                {
                    Debug.Log("Rotating Pipette");
                    myLocalRotateObj.localEulerAngles = new Vector3(5f, -23f, 0f);
                }
                currentlyTrackedObject.ToggleRotation();
            }
            else if (currentlyTrackedObject.GetIsRotated())
            {
                Debug.Log("Set object back to original rotation.");

                Vector3 resetAngles = currentlyTrackedObject.GetDefaultRotation();
                myLocalRotateObj.localEulerAngles = new Vector3(resetAngles.x, resetAngles.y, resetAngles.z);
                currentlyTrackedObject.ToggleRotation();
            }
        }



        return tResult;
    }
    private void HandleObjectRotation()
    {
        if (inputScript == null || objectToRotate == null || playerCamera == null) return;

        if (inputScript.isRotating)
        {

            Debug.Log("Else completed when you hit R");
            inputScript.LookDisable(); //move the disables to a seperate check. if you hit r but it runs the rest of the code, it may not reenable the look/move. add an enable to the end of the R key on glassware rotation?
            inputScript.MoveDisable();

            // do specific rotations for specific objects
            /*if ( IsRunningOnWebGL())
        {
          //if (!isFlip) 
          {
                if (TRotation()) {
            isFlip = true;
            inputScript.isRotating = false;
                return;
            }
          }
        }
        */

            Vector2 input = inputScript.rotationInput;

            if (input != Vector2.zero)
            {


                Debug.Log("input != completed when you hit R");

                //Debug.Log("Else completed when you hit R");
                float deltaTime = Time.deltaTime;
                float yaw = -input.x * rotationSpeed * deltaTime;
                float pitch = input.y * rotationSpeed * deltaTime;

                // Get camera-relative axes
                Vector3 camRight = playerCamera.transform.right;
                Vector3 camUp = playerCamera.transform.up;

                // Apply rotation around camera's right (pitch) and up (yaw)
                Quaternion pitchRotation = Quaternion.AngleAxis(pitch, camRight);
                Quaternion yawRotation = Quaternion.AngleAxis(yaw, camUp);

                Quaternion combinedRotation = yawRotation * pitchRotation;

                objectToRotate.rotation = combinedRotation * objectToRotate.rotation;

            }
            //objectToRotate.localScale = new Vector3(objectToRotate.localScale.x, -objectToRotate.localScale.y, objectToRotate.localScale.z);
        }
        else
        {
            inputScript.LookEnable();
            inputScript.MoveEnable();
            isFlip = false;
        }
    }
    #endregion
}
