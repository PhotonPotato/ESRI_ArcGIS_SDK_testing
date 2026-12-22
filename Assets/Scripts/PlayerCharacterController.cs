using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController), typeof(PlayerInputHandler))]
public class PlayerCharacterController : MonoBehaviour
{
    //[NonSerialized] public WeaponController m_weaponController;

    public PhysicsScene ThisPhysicsScene;

    private CharacterController controller;

    public Transform DummyCameraTransform;
    public Transform CameraPosition;
    [SerializeField] private float movementSpeed = 2.0f;
    [SerializeField] public float lookSensitivity = 1.0f;
    [SerializeField] public float adsSensitivityMultiplier = 1.0f;

    private PlayerInputHandler m_PlayerInputHandler;

    private PlayerInputSnapshot currentInputState;

    //private PlayerInventoryManager m_PlayerInventoryManager;

    public bool usingGamepad = false;

    public float groundDrag = .8f;
    public float aerialDrag = .9f;

    private float xRotation = 0f;
    private Vector3 m_LatestImpactSpeed;

    [Header("Movement Vars")]
    public Vector3 CharacterVelocity;
    public float gravity = -9.81f;
    private bool isGrounded;
    private bool isCrouching;
    private bool isSprinting;

    public float cayoteTime = .1f;
    public float cayoteTimer = 0;

    public bool isInMenu = false;

    // Crouch Vars
    private float initHeight;
    [SerializeField] private float crouchHeight;
    private float m_LastTimeJumped;
    private bool jumpWasPressed = false;
    private bool HasPressedJumpThisFrame = false;

    public float MaxSpeedOnGround = 10f;
    public float MaxSpeedInAir = 10f;
    public float MaxSpeedCrouchedRatio = .5f;
    public float AccelerationSpeedInAir = 25f;
    private float m_FootstepDistanceCounter;

    public float MovementSharpnessOnGround = 15f;

    public float JumpForce = 9f;
    public float SprintSpeedModifier = 1.5f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        m_PlayerInputHandler = GetComponent<PlayerInputHandler>();
        ThisPhysicsScene = gameObject.scene.GetPhysicsScene();
        initHeight = controller.height;
        controller.center = Vector3.up * (initHeight * 0.5f);
        if (crouchHeight <= 0f) crouchHeight = initHeight * 0.5f;
        if (DummyCameraTransform != null)
        {
            xRotation = DummyCameraTransform.eulerAngles.x;
            if (xRotation > 180f) xRotation -= 360f;
            transform.rotation = Quaternion.Euler(0f, DummyCameraTransform.eulerAngles.y, 0f);
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void FixedUpdate()
    {
        if (cayoteTimer > 0) cayoteTimer -= Time.fixedDeltaTime;
        RunPlayerUpdateWithInput(m_PlayerInputHandler.GeneratePlayerInputSnapshot());

        DummyCameraTransform.position = CameraPosition.position;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Runs a player update given a specific input snapshot
    /// </summary>
    /// <param name="snapshot">The given input snapshot to run player controls with</param>
    public void RunPlayerUpdateWithInput(PlayerInputSnapshot snapshot)
    {
        currentInputState = snapshot;

        //Debug.Log("Pre-movement " + transform.position);
        DoMovement();
        //Debug.Log("Pre-look " + transform.position);

        DoLooking();
        DoCrouch();

        isInMenu = false;
    }

    private void DoLooking()
    {
        Vector2 looking = GetPlayerLookInput();
        float lookX = looking.x * lookSensitivity * Time.fixedDeltaTime;
        float lookY = looking.y * lookSensitivity * Time.fixedDeltaTime;

        xRotation -= lookY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        
        transform.Rotate(Vector3.up * lookX);

        if (DummyCameraTransform != null)
            DummyCameraTransform.rotation = Quaternion.Euler(xRotation, transform.eulerAngles.y, 0f);
    }

    private void DoMovement()
    {
        HasPressedJumpThisFrame = false;

        if (controller == null) controller = GetComponent<CharacterController>();
        isGrounded = controller.isGrounded;

        isSprinting = GetPlayerSprintInput();

        float speedModifier = isSprinting ? SprintSpeedModifier : 1f;

        // converts move input to a worldspace vector based on our character's transform orientation
        Vector3 worldspaceMoveInput = transform.TransformVector(GetPlayerMovement());

        // handle grounded movement
        if (isGrounded)
        {
            //Update the cayote time
            cayoteTimer = cayoteTime;

            // calculate the desired velocity from inputs, max speed, and current slope
            Vector3 targetVelocity = worldspaceMoveInput * MaxSpeedOnGround * speedModifier;
            // reduce speed if crouching by crouch speed ratio
            if (isCrouching)
                targetVelocity *= MaxSpeedCrouchedRatio;
            //targetVelocity = GetDirectionReorientedOnSlope(targetVelocity.normalized, m_GroundNormal) *
            //                 targetVelocity.magnitude;
            

            // smoothly interpolate between our current velocity and the target velocity based on acceleration speed
            CharacterVelocity = Vector3.Lerp(CharacterVelocity, targetVelocity,
                MovementSharpnessOnGround * Time.fixedDeltaTime);

            /*
            // TODO: footsteps sound
            float chosenFootstepSfxFrequency =
                (isSprinting ? FootstepSfxFrequencyWhileSprinting : FootstepSfxFrequency);
            if (m_FootstepDistanceCounter >= 1f / chosenFootstepSfxFrequency)
            {
                m_FootstepDistanceCounter = 0f;
                AudioSource.PlayOneShot(FootstepSfx);
            }*/

            // Keep the controller in contact with the ground between moves.
            CharacterVelocity.y = -0.1f;

            // keep track of distance traveled for footsteps sound
            m_FootstepDistanceCounter += CharacterVelocity.magnitude * Time.fixedDeltaTime;
        }
        // handle air movement
        else
        {
            // add air acceleration
            CharacterVelocity += worldspaceMoveInput * AccelerationSpeedInAir * Time.fixedDeltaTime;

            // limit air speed to a maximum, but only horizontally
            float verticalVelocity = CharacterVelocity.y;
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(CharacterVelocity, Vector3.up);
            horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, MaxSpeedInAir * speedModifier);
            CharacterVelocity = horizontalVelocity + (Vector3.up * verticalVelocity);

            // apply the gravity to the velocity
            CharacterVelocity += Vector3.up * gravity * Time.fixedDeltaTime;
        }

        // jumping
        if (GetPlayerJumpInputDown() && (isGrounded || cayoteTimer > 0))
        {
            if (cayoteTimer > 0 && !isGrounded) Debug.Log("cayote");

            // force the crouch state to false
            if (SetCrouchingState(false, false))
            {
                // start by canceling out the vertical component of our velocity
                CharacterVelocity = new Vector3(CharacterVelocity.x, 0f, CharacterVelocity.z);

                // then, add the jumpSpeed value upwards
                CharacterVelocity += Vector3.up * JumpForce;

                // play sound
                //AudioSource.PlayOneShot(JumpSfx);

                // remember last time we jumped because we need to prevent snapping to ground for a short time
                m_LastTimeJumped = Time.time;
                HasPressedJumpThisFrame = true;

                // Force grounding to false
                isGrounded = false;
                cayoteTimer = 0;

                //m_GroundNormal = Vector3.up;
            }
        }

        // apply the final calculated velocity value as a character movement
        Vector3 capsuleBottomBeforeMove = GetCapsuleBottomHemisphere();
        Vector3 capsuleTopBeforeMove = GetCapsuleTopHemisphere(controller.height);

        //Debug.Log("pre move " + transform.position + "har vel " + CharacterVelocity);
        //Debug.Log("Should move " + (CharacterVelocity * Time.fixedDeltaTime) + " to " + (transform.position + CharacterVelocity * Time.fixedDeltaTime));
        controller.Move(CharacterVelocity * Time.fixedDeltaTime);
        //Debug.Log("post move " + transform.position);

        // detect obstructions to adjust velocity accordingly
        m_LatestImpactSpeed = Vector3.zero;
        if (ThisPhysicsScene.CapsuleCast(capsuleBottomBeforeMove, capsuleTopBeforeMove, controller.radius,
            CharacterVelocity.normalized, out RaycastHit hit, CharacterVelocity.magnitude * Time.fixedDeltaTime, -1,
            QueryTriggerInteraction.Ignore))
        {
            // We remember the last impact speed because the fall damage logic might need it
            m_LatestImpactSpeed = CharacterVelocity;

            CharacterVelocity = Vector3.ProjectOnPlane(CharacterVelocity, hit.normal);
        }
    }

    private void DoCrouch()
    {
        if (currentInputState.crouchInput)
        {
            controller.height = crouchHeight;
            isCrouching = true;
        }
        else if (!ThisPhysicsScene.Raycast(transform.position + Vector3.up * crouchHeight,
                     Vector3.up, initHeight - crouchHeight, ~0, QueryTriggerInteraction.Ignore))
        {
            controller.height = initHeight;
            isCrouching = false;
        }
        controller.center = Vector3.up * (controller.height * 0.5f);
    }

    public Vector3 GetPlayerMovement()
    {
        Vector2 rawInput = currentInputState.moveInput;

        //I think the laggy movement sometimes comes from input system sucking ass here
        //Debug.Log(rawInput.ToString()); 

        //if (isADS) rawInput *= m_weaponController.currentWeaponBehavior.movementSpeedMultiplierOnADS;

        return new Vector3(rawInput.x, 0f, rawInput.y);
    }

    public Vector2 GetPlayerLookInput()
    {
        return currentInputState.lookInput;
    }

    public bool GetPlayerSprintInput()
    {
        //Dont allow sprinting if the gun has a scope
        //if (isADS && m_weaponController.currentWeaponBehavior.type == WeaponType.Sniper) return false;

        return currentInputState.sprintInput;
    }

    public bool GetPlayerJumpInputDown()
    {
        //Don't let teh player jump if they are in a menu,
        //the same binding is used to interact with menus (the "a" button)
        if (isInMenu) return false;

        bool jumpRaw = currentInputState.jumpInput;
        bool output;

        if (jumpRaw && !jumpWasPressed)
        {
            output = true;
        }
        else
        {
            output = false;
        }

        jumpWasPressed = jumpRaw;

        return output;
    }

    // Gets the center point of the bottom hemisphere of the character controller capsule    
    Vector3 GetCapsuleBottomHemisphere()
    {
        return transform.position + (transform.up * controller.radius);
    }

    // Gets the center point of the top hemisphere of the character controller capsule    
    Vector3 GetCapsuleTopHemisphere(float atHeight)
    {
        return transform.position + (transform.up * (atHeight - controller.radius));
    }

    bool SetCrouchingState(bool crouched, bool ignoreObstructions)
    {
        // set appropriate heights
        if (crouched)
        {
            //m_TargetCharacterHeight = CapsuleHeightCrouching;
        }
        else
        {
            /*
            // Detect obstructions
            if (!ignoreObstructions)
            {
                Collider[] standingOverlaps = Physics.OverlapCapsule(
                    GetCapsuleBottomHemisphere(),
                    GetCapsuleTopHemisphere(CapsuleHeightStanding),
                    controller.radius,
                    -1,
                    QueryTriggerInteraction.Ignore);
                foreach (Collider c in standingOverlaps)
                {
                    if (c != controller)
                    {
                        return false;
                    }
                }
            }/*

            //m_TargetCharacterHeight = CapsuleHeightStanding;
        }

       /* if (OnStanceChanged != null)
        {
            OnStanceChanged.Invoke(crouched);
        }*/

            
        }
        isCrouching = crouched;
        return true;
    }
}
