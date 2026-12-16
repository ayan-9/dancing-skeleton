using UnityEngine;

namespace DancingSkeleton
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 4f, runSpeed = 7.5f, jumpHeight = 1.6f, gravity = -22f, turnSpeed = 12f;
        CharacterController cc;
        CharacterAnimator anim;
        Vector3 velocity;
        bool wasGrounded = true;
        float stepTimer;
        public static PlayerController I { get; private set; }
        public static Vector3? AutoTarget;
        bool forceJump;
        void ForceJump() { if (AutoTest.Active) forceJump = true; }   // used only by AutoTest to walk the player

        public Vector3 Center => transform.position + Vector3.up * 1.0f;

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            anim = GetComponent<CharacterAnimator>();
        }

        bool Locked => GameManager.I != null && GameManager.I.InputLocked;

        void Update()
        {
            bool grounded = cc.isGrounded;
            if (grounded && velocity.y < 0) velocity.y = -2f;

            Vector3 move = Vector3.zero;
            if (!Locked)
            {
                var cam = Camera.main != null ? Camera.main.transform : transform;
                Vector3 fwd = cam.forward; fwd.y = 0; fwd.Normalize();
                Vector3 right = cam.right; right.y = 0; right.Normalize();
                Vector2 input = GameInput.Move;
                move = fwd * input.y + right * input.x;
                if (AutoTest.Active && AutoTarget.HasValue)
                {
                    Vector3 to = AutoTarget.Value - transform.position; to.y = 0;
                    move = to.magnitude > 0.4f ? to.normalized : Vector3.zero;
                }
                if (move.sqrMagnitude > 1) move.Normalize();

                bool jumpPressed = GameInput.Jump || forceJump;
                forceJump = false;
                if (grounded && jumpPressed)
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    anim?.PlayOnce("jump", "fall", 1.5f);
                    AudioSynth.I.Sfx("whoosh", 0.4f, 1.4f);
                }
            }

            bool running = GameInput.Run;
            float speed = running ? runSpeed : walkSpeed;
            Vector3 horizontal = move * speed;
            if (move.sqrMagnitude > 0.01f)
            {
                var target = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * turnSpeed);
            }

            velocity.y += gravity * Time.deltaTime;
            cc.Move((horizontal + Vector3.up * velocity.y) * Time.deltaTime);

            if (anim != null && Locked && !anim.Busy && (anim.State == "walk" || anim.State == "run" || anim.State == "fall"))
                anim.Play("idle");
            if (anim != null && !anim.Busy && !Locked)
            {
                if (!cc.isGrounded && velocity.y < -3f) anim.Play("fall");
                else if (cc.isGrounded)
                {
                    if (move.sqrMagnitude > 0.01f) anim.Play(running ? "run" : "walk");
                    else anim.Play("idle");
                }
            }
            if (cc.isGrounded && !wasGrounded && velocity.y < -6f) AudioSynth.I.Sfx("step", 0.6f, 0.8f);
            if (cc.isGrounded && move.sqrMagnitude > 0.01f)
            {
                stepTimer -= Time.deltaTime * (running ? 1.6f : 1f);
                if (stepTimer <= 0) { stepTimer = 0.42f; AudioSynth.I.Sfx("step", 0.18f, Random.Range(0.9f, 1.15f)); }
            }
            wasGrounded = cc.isGrounded;

            // fell out of the world? put the player back
            if (transform.position.y < -20f && GameManager.I != null) GameManager.I.RespawnPlayer();
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            cc.enabled = true;
            velocity = Vector3.zero;
        }

        public void Face(Vector3 worldPoint)
        {
            var d = worldPoint - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }

        public CharacterAnimator Anim => anim;
    }
}
