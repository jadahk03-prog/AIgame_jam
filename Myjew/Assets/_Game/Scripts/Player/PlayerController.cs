using UnityEngine;
using UnityEngine.InputSystem;
using LightEscape.Gimmicks;

namespace LightEscape.Player
{
    public enum PlayerState { Normal, Crouch, Hide, Buried, Crawl, Hang, Underwater, Dead }

    [RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] float speed = 4.8f, crouchSpeed = 2.9f;
        [SerializeField] float jumpHeight = 1.2f, gravity = -25f;
        [SerializeField] float coyoteTime = .1f, jumpBuffer = .1f;
        [SerializeField] float standingHeight = 1.8f, crouchHeight = .9f;

        public PlayerState State { get; private set; }
        public PickupItem Meat { get; private set; }
        public FenceExit Cutters { get; private set; }
        public float Frost => State == PlayerState.Buried ? Mathf.Clamp01(1 - (buriedUntil - Time.time) / burialDuration) : 0;
        float buriedUntil, burialDuration;
        bool releasedCover;
        readonly Collider[] zones = new Collider[12];

        public T Zone<T>() where T : Component
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * .12f,
                .09f, zones, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (zones[i].isTrigger && zones[i].TryGetComponent<T>(out var zone)) return zone;
            return null;
        }
        public Vector3 RailDirection { get; private set; } = Vector3.right;

        CharacterController motor;
        readonly Collider[] clearance = new Collider[2];
        InputAction move, jump, crouch;
        Vector3 origin;
        float vertical, groundedUntil = -1, jumpUntil = -1;

        void Start()
        {
            motor = GetComponent<CharacterController>();
            var map = GetComponent<PlayerInput>().actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            jump = map.FindAction("Jump", true);
            crouch = map.FindAction("Crouch", true);
            SetRailDirection(RailDirection);
            SetHeight(standingHeight);
        }

        public void SetRailDirection(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < .0001f) return;
            RailDirection = direction.normalized;
            origin = transform.position;
        }

        public void SetDead(bool dead)
        {
            Meat = null;
            Cutters = null;
            releasedCover = false;
            State = dead ? PlayerState.Dead : PlayerState.Normal;
            vertical = 0;
            groundedUntil = jumpUntil = -1;
            if (!dead && motor) SetHeight(standingHeight);
        }

        void SetHeight(float height)
        {
            motor.height = height;
            motor.center = Vector3.up * (height / 2);
        }

        bool CanStand()
        {
            var bottom = transform.position + Vector3.up * (crouchHeight - motor.radius);
            var top = bottom + Vector3.up * (standingHeight - crouchHeight);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, motor.radius, clearance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return count == 0 || (count == 1 && clearance[0] == motor);
        }

        void Update()
        {
            if (State == PlayerState.Dead || Time.deltaTime <= 0) return;
            bool low = crouch.IsPressed();
            float x = move.ReadValue<Vector2>().x;
            bool jumping = jump.WasPressedThisFrame();
            if (Cutters && Cutters.Open) Cutters = null;
            if (motor.isGrounded && !Cutters)
            {
                var fence = Zone<FenceExit>();
                if (fence && fence.TryCollect(this)) Cutters = fence;
            }
            if (Cutters && (Cutters.IsCutting || (jumping && motor.isGrounded && Cutters.TryCut())))
            {
                // 절단 입력이 점프 버퍼에 남지 않게 한다. 빛 판정은 계속 진행된다.
                jumpUntil = -1;
                return;
            }
            if (State == PlayerState.Crawl && !Zone<Culvert>()) State = PlayerState.Crouch;
            if (motor.isGrounded && low && Zone<Culvert>() && State != PlayerState.Crawl)
            {
                State = PlayerState.Crawl;
                SetHeight(crouchHeight);
            }
            if (State == PlayerState.Crawl)
            {
                low = true;
                jumping = false;
                jumpUntil = -1;
            }
            bool moving = Mathf.Abs(x) > .01f;
            if (!low) releasedCover = false;
            if (State == PlayerState.Hide || State == PlayerState.Buried)
            {
                bool cold = State == PlayerState.Buried && Time.time >= buriedUntil;
                if (!moving && !jumping && !cold) return;
                State = PlayerState.Crouch;
                releasedCover = true;
                if (jumping || cold) low = false;
            }
            if (motor.isGrounded && State != PlayerState.Crawl)
            {
                var item = Zone<PickupItem>();
                if (!Meat && item && item.State == PickupItem.Status.Ready)
                {
                    Meat = item;
                    item.Take();
                }
                var spot = Zone<HideSpot>();
                var drift = Zone<SnowDrift>();
                if (low && !releasedCover && !jumping && (spot || drift) &&
                    (!moving || crouch.WasPressedThisFrame()))
                {
                    SetHeight(crouchHeight);
                    State = spot ? PlayerState.Hide : PlayerState.Buried;
                    if (!spot)
                    {
                        burialDuration = drift.Duration;
                        buriedUntil = Time.time + burialDuration;
                    }
                    return;
                }
                if (Meat && !spot && !drift && crouch.WasPressedThisFrame())
                {
                    Meat.Throw(this);
                    Meat = null;
                }
            }
            if (low && State == PlayerState.Normal)
            {
                State = PlayerState.Crouch;
                SetHeight(crouchHeight);
            }
            else if (!low && State == PlayerState.Crouch && CanStand())
            {
                State = PlayerState.Normal;
                SetHeight(standingHeight);
            }

            if (Mathf.Abs(x) > .001f)
                transform.rotation = Quaternion.LookRotation(RailDirection * Mathf.Sign(x));

            float now = Time.time;
            if (motor.isGrounded && vertical <= 0)
            {
                groundedUntil = now + coyoteTime;
                vertical = -2;
            }
            if (jumping) jumpUntil = now + jumpBuffer;
            if (State == PlayerState.Normal && now <= groundedUntil && now <= jumpUntil)
            {
                vertical = Mathf.Sqrt(-2 * gravity * jumpHeight);
                jumpUntil = groundedUntil = -1;
            }

            float dt = Time.deltaTime;
            float rate = State == PlayerState.Crouch ? crouchSpeed : speed;
            float step = x * rate * dt;
            var box = Zone<PushableBox>();
            if (box)
                step = box.Resolve(transform.position.x, step,
                    motor.isGrounded && State == PlayerState.Normal && vertical <= 0);
            var delta = RailDirection * step + Vector3.up * ((vertical + gravity * dt / 2) * dt);
            vertical += gravity * dt;
            var flags = motor.Move(delta);
            if ((flags & CollisionFlags.Above) != 0) vertical = Mathf.Min(vertical, 0);

            var side = Vector3.Cross(Vector3.up, RailDirection);
            float lateralError = Vector3.Dot(transform.position - origin, side);
            if (Mathf.Abs(lateralError) > .00001f) transform.position -= side * lateralError;
        }
    }
}
