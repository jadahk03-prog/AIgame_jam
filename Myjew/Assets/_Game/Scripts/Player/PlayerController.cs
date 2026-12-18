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
        float entryDirection;
        bool thawing;
        public bool SnowProtected => State == PlayerState.Buried;
        public float BuriedSeconds => State == PlayerState.Buried ? Time.time - (buriedUntil - burialDuration) : 0;
        public bool CanDropMeat => Meat && motor.isGrounded &&
            (State == PlayerState.Normal || State == PlayerState.Crouch) &&
            !Zone<HideSpot>() && !Zone<SnowDrift>();
        bool releasedCover;
        readonly Collider[] zones = new Collider[12];

        public T Zone<T>() where T : Component
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * .12f,
                typeof(T) == typeof(SnowDrift) ? .4f : .09f, zones, Physics.AllLayers, QueryTriggerInteraction.Collide);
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
            thawing = false;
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

        bool TryBury(float x)
        {
            if (!motor.isGrounded || thawing || (State != PlayerState.Normal && State != PlayerState.Crouch))
                return false;
            var snow = Zone<SnowDrift>();
            if (!snow) return false;
            SetHeight(crouchHeight);
            State = PlayerState.Buried;
            burialDuration = snow.Duration;
            buriedUntil = Time.time + burialDuration;
            entryDirection = Mathf.Abs(x) > .01f ? Mathf.Sign(x) : 0;
            jumpUntil = -1;
            return true;
        }

        void Update()
        {
            if (State == PlayerState.Dead || Time.deltaTime <= 0) return;
            bool low = crouch.IsPressed();
            if (thawing)
            {
                if (!low || !Zone<SnowDrift>()) thawing = false;
                else low = false;
            }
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
            if (SnowProtected)
            {
                if (!jumping && Time.time < buriedUntil && Zone<SnowDrift>())
                {
                    if (!moving) entryDirection = 0;
                    if (!moving || x * entryDirection > 0) return;
                    // A new movement input moves through the snow without restarting the timer.
                    motor.Move((RailDirection * (x * crouchSpeed) + Vector3.down * 2) * Time.deltaTime);
                    if (Zone<SnowDrift>()) return;
                    State = PlayerState.Crouch;
                    if (!low && CanStand())
                    {
                        SetHeight(standingHeight);
                        State = PlayerState.Normal;
                    }
                    return;
                }
                thawing = Time.time >= buriedUntil;
                State = PlayerState.Crouch;
                if (jumping || thawing) low = false;
            }
            if (State == PlayerState.Hide)
            {
                if (!moving && !jumping) return;
                State = PlayerState.Crouch;
                releasedCover = true;
                if (jumping) low = false;
            }
            if (low && !jumping && TryBury(x)) return;
            var item = Zone<PickupItem>();
            bool collected = !Meat && item && item.State == PickupItem.Status.Ready;
            if (collected)
            {
                Meat = item;
                item.Take();
            }
            if (motor.isGrounded && State != PlayerState.Crawl)
            {
                var spot = Zone<HideSpot>();
                if (low && !releasedCover && !jumping && spot &&
                    (!moving || crouch.WasPressedThisFrame()))
                {
                    SetHeight(crouchHeight);
                    State = PlayerState.Hide;
                    return;
                }
                if (!collected && crouch.WasPressedThisFrame() && CanDropMeat)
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
            // Resolve landing and crossing into snow before detectors run in LateUpdate.
            if (low && !jumping) TryBury(x);
        }
    }
}
