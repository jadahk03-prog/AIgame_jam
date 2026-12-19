using UnityEngine;
using UnityEngine.InputSystem;
using LightEscape.Gimmicks;

namespace LightEscape.Player
{
    public enum PlayerState { Normal, Crouch, Hide, Buried, Crawl, Hang, Underwater, Dead, Climb, Rope }

    [RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] float speed = 4.8f, crouchSpeed = 2.9f;
        [SerializeField] float gravity = -25f;
        [SerializeField] float coyoteTime = .1f;
        [SerializeField] float standingHeight = 1.8f, crouchHeight = .9f;

        public PlayerState State { get; private set; }
        // 이번 프레임에 상자를 실제로 밀고 있는지(미는 동작용)
        public bool Pushing { get; private set; }
        public PickupItem Meat { get; private set; }
        public FenceExit Cutters { get; private set; }
        public float Frost => State == PlayerState.Buried ? Mathf.Clamp01(1 - (buriedUntil - Time.time) / burialDuration) : 0;
        float buriedUntil, burialDuration;
        float entryDirection;
        bool thawing;
        public bool SnowProtected => State == PlayerState.Buried;
        public float BuriedSeconds => State == PlayerState.Buried ? Time.time - (buriedUntil - burialDuration) : 0;
        public bool CanDropMeat => Meat && motor.isGrounded &&
            (State == PlayerState.Normal || State == PlayerState.Crouch);
        static bool DropPressed() =>
            (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
        bool releasedCover;
        readonly Collider[] zones = new Collider[12];

        // 챕터 시작 x (숲, 바다, 도시). 새 챕터에 들어서면 이전 챕터의 물품을 내려놓는다.
        [SerializeField] float[] chapterStarts = { 174, 316, 462 };
        int chapter;

        // 바다: 보트 사다리 매달리기 / 잠수
        [SerializeField] float hangSpeed = 1.6f, diveSeconds = .4f, climbSeconds = 1.1f;
        MovingBoat boat;
        BreathMeter breath;
        float hangX, depth, attach = 1, climbT;
        Vector3 attachFrom, climbFrom, climbTo;
        bool diveLocked, climbing;
        public MovingBoat Boat => boat;

        // 도시: 사다리 오르기 / 줄 매달려 건너기
        Ladder ladder;
        Rope rope;
        float ropeX, stepT;
        Vector3 stepFrom, stepTo;
        bool stepping;
        public bool OnLadder => ladder;
        public bool OnRope => rope;
        public float HangX => hangX;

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
        float vertical, groundedUntil = -1;

        void Start()
        {
            motor = GetComponent<CharacterController>();
            var map = GetComponent<PlayerInput>().actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            jump = map.FindAction("Jump", true);
            crouch = map.FindAction("Crouch", true);
            breath = GetComponent<BreathMeter>();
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
            climbing = stepping = false;
            if (ladder || rope) motor.enabled = true;
            ladder = null;
            rope = null;
            climbing = false;
            // 재시작 중 보트가 Hang()으로 다시 붙여 두었으면 매달린 상태로 깨어난다.
            if (dead) boat = null;
            State = dead ? PlayerState.Dead : boat ? PlayerState.Hang : PlayerState.Normal;
            vertical = 0;
            groundedUntil = -1;
            if (!dead && motor && !boat) SetHeight(standingHeight);
        }

        public void Hang(MovingBoat target, float localX, bool blend)
        {
            boat = target;
            hangX = target.ClampHang(localX);
            depth = 0;
            diveLocked = climbing = false;
            if (State != PlayerState.Dead) State = PlayerState.Hang;
            vertical = 0;
            groundedUntil = -1;
            SetHeight(standingHeight);
            motor.enabled = false;
            attachFrom = transform.position;
            attach = blend ? 0 : 1;
            transform.rotation = Quaternion.LookRotation(Vector3.forward);
            if (!blend) transform.position = target.HangPoint(hangX, 0);
        }

        void LeaveChapterItems()
        {
            float px = transform.position.x;
            int current = 0;
            while (current < chapterStarts.Length && px >= chapterStarts[current]) current++;
            if (current <= chapter) return;
            chapter = current;
            if (Meat)
            {
                Meat.Consume();
                Meat = null;
            }
            if (Cutters && !Cutters.IsCutting) Cutters = null;
        }

        void UpdateHang(float x, bool low, bool jumping)
        {
            float dt = Time.deltaTime;
            if (climbing)
            {
                climbT = Mathf.MoveTowards(climbT, 1, dt / climbSeconds);
                float s = Mathf.SmoothStep(0, 1, climbT);
                transform.position = Vector3.Lerp(climbFrom, climbTo, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * 1.1f);
                // 부두로 오를 때: 앞부분은 선체를 짚고 기어오르는 동작(손발 번갈아),
                // 뒷부분은 몸을 낮춘 채 부두 위로 올라서며 진행 방향으로 돈다(매달린 자세로 미끄러지지 않게).
                bool onDock = climbT >= .6f;
                State = onDock ? PlayerState.Crouch : PlayerState.Climb;
                if (onDock)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(RailDirection), 12 * dt);
                if (climbT < 1) return;
                boat = null;
                climbing = false;
                motor.enabled = true;
                State = PlayerState.Normal;
                transform.rotation = Quaternion.LookRotation(RailDirection);
                SetRailDirection(RailDirection);
                return;
            }

            bool arrived = boat.Arrived;
            if (!low) diveLocked = false;
            if (jumping || arrived || (breath && breath.Empty)) diveLocked = true;
            bool dive = low && !diveLocked && (!breath || breath.CanDive);
            depth = Mathf.MoveTowards(depth, dive ? 1 : 0, dt / diveSeconds);
            // 머리가 물에 잠긴 뒤부터 잠수로 본다.
            State = depth >= .5f ? PlayerState.Underwater : PlayerState.Hang;

            if (arrived) hangX = Mathf.MoveTowards(hangX, boat.HangMax, 3 * dt);
            else hangX = boat.ClampHang(hangX + x * hangSpeed * dt);
            if (State == PlayerState.Hang) hangX = boat.Shove(hangX);

            attach = Mathf.MoveTowards(attach, 1, dt / .6f);
            var target = boat.HangPoint(hangX, Mathf.SmoothStep(0, 1, depth));
            // 사다리 칸을 한 칸씩 짚으며 오르내리는 느낌의 작은 들썩임 (양 끝에서는 0)
            target.y += Mathf.Sin(depth * Mathf.PI * 6) * .05f;
            transform.position = attach < 1
                ? Vector3.Lerp(attachFrom, target, Mathf.SmoothStep(0, 1, attach)) : target;
            transform.rotation = Quaternion.LookRotation(Vector3.forward);

            if (arrived && depth <= 0 && attach >= 1 && hangX >= boat.HangMax - .01f)
            {
                climbing = true;
                climbT = 0;
                climbFrom = transform.position;
                climbTo = boat.Landing;
            }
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
            return true;
        }

        // 사다리 아래에서 ↑, 또는 옥상 끝에서 줄 쪽으로 걸어가면 붙잡는다.
        bool TryGrab(float x)
        {
            if (!motor.isGrounded || (State != PlayerState.Normal && State != PlayerState.Crouch)) return false;
            var steps = Zone<Ladder>();
            if (steps && jump.IsPressed())
            {
                ladder = steps;
                State = PlayerState.Climb;
                SetHeight(standingHeight);
                motor.enabled = false;
                vertical = 0;
                transform.position = new Vector3(steps.X, Mathf.Max(transform.position.y, steps.Bottom), transform.position.z);
                transform.rotation = Quaternion.LookRotation(Vector3.forward);
                return true;
            }
            var line = Zone<Rope>();
            if (!line) return false;
            float px = transform.position.x;
            bool fromStart = px <= line.StartX + .05f && x > .3f;
            bool fromEnd = px >= line.EndX - .05f && x < -.3f;
            if (!fromStart && !fromEnd) return false;
            rope = line;
            ropeX = fromStart ? line.StartX + .3f : line.EndX - .3f;
            State = PlayerState.Rope;
            SetHeight(crouchHeight);
            motor.enabled = false;
            vertical = 0;
            return true;
        }

        void UpdateLadder()
        {
            float dir = (jump.IsPressed() ? 1 : 0) - (crouch.IsPressed() ? 1 : 0);
            var p = transform.position;
            p.y = Mathf.Min(ladder.Top, p.y + dir * ladder.ClimbSpeed * Time.deltaTime);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(Vector3.forward);
            if (p.y >= ladder.Top - .001f)
            {
                // 꼭대기: 옥상으로 한 번에 올라선다.
                StartStep(ladder.Landing);
                ladder = null;
            }
            else if (p.y <= ladder.Bottom + .001f && dir < 0)
            {
                ladder = null;
                motor.enabled = true;
                State = PlayerState.Normal;
            }
        }

        void UpdateRope(float x)
        {
            ropeX += x * rope.HandSpeed * Time.deltaTime;
            // 줄을 잡으면 몸이 줄 아래까지 부드럽게 끌려 올라간다(높은 줄이라 순간이동처럼 보이지 않게).
            float hangY = Mathf.MoveTowards(transform.position.y, rope.BodyY + Mathf.Abs(Mathf.Sin(ropeX * 2.4f)) * .06f, 6 * Time.deltaTime);
            transform.position = new Vector3(ropeX, hangY, transform.position.z);
            if (Mathf.Abs(x) > .01f) transform.rotation = Quaternion.LookRotation(Vector3.right * Mathf.Sign(x));
            if (ropeX >= rope.EndX)
            {
                StartStep(new Vector3(rope.EndX + .5f, rope.FloorY + .03f, transform.position.z));
                rope = null;
            }
            else if (ropeX <= rope.StartX)
            {
                StartStep(new Vector3(rope.StartX - .5f, rope.FloorY + .03f, transform.position.z));
                rope = null;
            }
        }

        void StartStep(Vector3 to)
        {
            stepping = true;
            stepT = 0;
            stepFrom = transform.position;
            stepTo = to;
        }

        void UpdateStep()
        {
            stepT = Mathf.MoveTowards(stepT, 1, Time.deltaTime / .45f);
            float s = Mathf.SmoothStep(0, 1, stepT);
            transform.position = Vector3.Lerp(stepFrom, stepTo, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * .35f);
            if (stepT < 1) return;
            stepping = false;
            motor.enabled = true;
            State = PlayerState.Normal;
            SetHeight(standingHeight);
            vertical = -2;
            transform.rotation = Quaternion.LookRotation(RailDirection);
        }

        void Update()
        {
            Pushing = false;
            if (State == PlayerState.Dead || Time.deltaTime <= 0) return;
            LeaveChapterItems();
            if (boat)
            {
                UpdateHang(move.ReadValue<Vector2>().x, crouch.IsPressed(), jump.WasPressedThisFrame());
                return;
            }
            if (stepping)
            {
                UpdateStep();
                return;
            }
            if (ladder)
            {
                UpdateLadder();
                return;
            }
            if (rope)
            {
                UpdateRope(move.ReadValue<Vector2>().x);
                return;
            }
            if (TryGrab(move.ReadValue<Vector2>().x)) return;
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
            // 철조망 절단: 스페이스를 연타해 게이지를 채운다. 좌우로 움직이면 멈춘다(게이지는 천천히 줄어든다).
            if (Cutters && Cutters.IsCutting)
            {
                if (Mathf.Abs(move.ReadValue<Vector2>().x) > .5f) Cutters.StopCutting();
                else
                {
                    if (jumping) Cutters.Mash();
                    return;
                }
            }
            else if (Cutters && jumping && motor.isGrounded && Cutters.TryCut())
            {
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
            // 고기 던지기: F(게임패드 왼쪽 버튼). 진행 방향의 반대쪽(뒤)으로 던진다.
            if (!collected && DropPressed() && CanDropMeat)
            {
                Meat.Throw(this);
                Meat = null;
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
            // 점프는 없앴다(사용자 요청). 스페이스는 철조망 절단과 보트 매달리기에서만 쓴다.

            float dt = Time.deltaTime;
            float rate = State == PlayerState.Crouch ? crouchSpeed : speed;
            float step = x * rate * dt;
            var box = Zone<PushableBox>();
            if (box)
                step = box.Resolve(transform.position.x, step,
                    motor.isGrounded && State == PlayerState.Normal && vertical <= 0);
            Pushing = box && box.Moving;
            var delta = RailDirection * step + Vector3.up * ((vertical + gravity * dt / 2) * dt);
            // 경사면(해안 비탈, 계단): 이동을 면을 따라 기울여, 내리막·오르막에서도 평지와 같은 빠르기로 걷는다.
            if (motor.isGrounded && vertical <= 0 && Mathf.Abs(step) > 0 &&
                Physics.Raycast(transform.position + Vector3.up * .3f, Vector3.down, out var floor, .9f,
                    ~(1 << LightEscape.Core.GameLayers.Player), QueryTriggerInteraction.Ignore) &&
                floor.normal.y < .999f && floor.normal.y > .5f)
            {
                var along = Vector3.ProjectOnPlane(RailDirection * step, floor.normal);
                float flat = new Vector2(along.x, along.z).magnitude;
                if (flat > 1e-5f) delta = along * (Mathf.Abs(step) / flat) + Vector3.down * .02f;
            }
            vertical += gravity * dt;
            var flags = motor.Move(delta);
            if ((flags & CollisionFlags.Above) != 0) vertical = Mathf.Min(vertical, 0);

            var side = Vector3.Cross(Vector3.up, RailDirection);
            float lateralError = Vector3.Dot(transform.position - origin, side);
            if (Mathf.Abs(lateralError) > .00001f) transform.position -= side * lateralError;
            // Resolve landing and crossing into snow before detectors run in LateUpdate.
            if (low && !jumping) TryBury(x);
            // 부두 끝에서 떨어지거나 뛰어내려 보트 옆면에 닿으면 매달린다.
            if (!motor.isGrounded && vertical <= 0 &&
                (State == PlayerState.Normal || State == PlayerState.Crouch))
            {
                var rail = Zone<MovingBoat>();
                if (rail && rail.CanBoard)
                {
                    Hang(rail, transform.position.x - rail.transform.position.x, true);
                    rail.Boarded(this);
                }
            }
        }
    }
}
