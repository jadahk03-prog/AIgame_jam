using LightEscape.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightEscape.Gimmicks
{
    /// <summary>
    /// 매달려 오르는 사슬·밧줄·배관(rigid는 흔들리지 않는다). 바로 앞에서 ↑를 누르거나 지붕 끝에서 이쪽으로 달려가면 저절로 뛰어 잡는다. ↑를 누르고 있으면 오르고, 앉기(↓)는 내려가고, 좌우는 뛰어내린다.
    /// 가려는 쪽이 벽이면 뛰지 않으므로, 방향키와 ↑를 같이 누르고 있으면 꼭대기에서 저절로 넘어간다.
    /// 이 오브젝트의 위치가 매단 지점이다. PlayerController는 매달린 동안만 잠시 끈다.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ClimbChain : MonoBehaviour
    {
        [SerializeField] float length = 8, climbSpeed = 2.2f, slideSpeed = 3.2f;
        [SerializeField] float leapSpeed = 4.8f, leapUp = 6.5f, gravity = -25, grip = 1.5f, hopReach = 2.9f;
        [SerializeField] bool rigid;
        public void Configure(float value, bool fixedPipe = false)
        {
            length = value;
            rigid = fixedPipe;
        }
        public bool Holding => state == Mode.Hold;

        enum Mode { Idle, Hop, Hold, Leap }
        Mode state;
        PlayerController player;
        CharacterController motor;
        Animator body;
        InputAction move, jump, crouch;
        float distance, angle, spin, cooldown, vertical, direction, blend, hopSeconds;
        Vector3 from;
        bool ready;

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            if (!player) { enabled = false; return; }
            motor = player.GetComponent<CharacterController>();
            var map = player.GetComponent<PlayerInput>().actions.FindActionMap("Player",true);
            move = map.FindAction("Move",true);
            jump = map.FindAction("Jump",true);
            crouch = map.FindAction("Crouch",true);
            foreach (var candidate in player.GetComponentsInChildren<Animator>())
                if (candidate.runtimeAnimatorController) body = candidate;
        }

        // PlayerVisual이 매 프레임 끄므로 그 뒤에 매달린 자세를 켠다. 손이 배관에 닿도록 몸은 조금 뒤로 뺀다.
        void LateUpdate()
        {
            if (!body || state != Mode.Hold) return;
            body.SetBool("IsHanging",true);
            body.transform.parent.localPosition = Vector3.back * .2f;
        }

        void OnDisable()
        {
            if (state != Mode.Idle) Release();
        }

        Vector3 Point(float d) => transform.position + Quaternion.Euler(0,0,angle) * Vector3.down * d;

        void Release()
        {
            state = Mode.Idle;
            cooldown = .35f;
            if (player) player.enabled = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            // 잡거나 놓을 때 살짝 흔들리다 멎는다.
            spin += (-angle * 9 - spin * 1.1f) * dt;
            if (rigid) spin = 0;
            angle += spin * dt;
            transform.rotation = Quaternion.Euler(0,0,angle);
            cooldown -= dt;
            if (state != Mode.Idle && player.State == PlayerState.Dead) { Release(); return; }
            float x = move.ReadValue<Vector2>().x;
            if (state == Mode.Idle)
            {
                TryGrab(x);
                if (state == Mode.Idle) TryHop(x);
            }
            else if (state == Mode.Hop) Hop(x,dt);
            else if (state == Mode.Hold) Hold(x,dt);
            else Leap(dt);
        }

        void TryGrab(float x)
        {
            if (cooldown > 0 || !player.enabled || motor.isGrounded || player.State != PlayerState.Normal) return;
            var hands = player.transform.position + Vector3.up * grip;
            float d = transform.position.y - hands.y;
            if (d < .3f || d > length + .2f || Mathf.Abs(hands.x - Point(d).x) > .45f) return;
            state = Mode.Hold;
            player.enabled = false;
            distance = Mathf.Min(d,length - .1f);
            spin += x * 28;
            ready = false;
        }

        // 게임에 점프가 없으므로 땅에서도 잡을 수 있어야 한다: 바로 앞에서 ↑, 또는 낭떠러지 끝에서 이쪽으로 걸어가기.
        void TryHop(float x)
        {
            if (cooldown > 0 || !player.enabled || !motor.isGrounded || player.State != PlayerState.Normal) return;
            var feet = player.transform.position;
            float d = transform.position.y - feet.y - grip, gap = transform.position.x - feet.x, far = Mathf.Abs(gap);
            if (d < .5f || d > length + 1.2f) return;
            bool near = far < .7f && jump.IsPressed();
            bool edge = far < hopReach && far > .4f && Mathf.Abs(x) > .3f && Mathf.Sign(x) == Mathf.Sign(gap) &&
                !Physics.Raycast(feet + new Vector3(Mathf.Sign(gap) * .3f,.3f,0),Vector3.down,1.2f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if (!near && !edge) return;
            state = Mode.Hop;
            player.enabled = false;
            from = feet;
            distance = Mathf.Clamp(d - .35f,.5f,length - .1f);
            hopSeconds = Mathf.Max(.25f,far / leapSpeed);
            blend = 0;
            ready = false;
        }

        void Hop(float x, float dt)
        {
            blend = Mathf.MoveTowards(blend,1,dt / hopSeconds);
            var goal = Point(distance) + Vector3.down * grip;
            var at = Vector3.Lerp(from,goal,blend) + Vector3.up * (Mathf.Sin(blend * Mathf.PI) * .35f);
            motor.Move(at - player.transform.position);
            if (blend < 1) return;
            state = Mode.Hold;
            spin += x * 28;
        }

        void Hold(float x, float dt)
        {
            // 달려와 잡은 방향키를 뗀 다음부터 좌우가 뛰어내리기로 바뀐다.
            if (Mathf.Abs(x) < .1f) ready = true;
            if (jump.IsPressed()) distance -= climbSpeed * dt;
            else if (crouch.IsPressed()) distance += slideSpeed * dt;
            distance = Mathf.Max(distance,.5f);
            if (distance > length + .15f)
            {
                direction = 0;
                vertical = 0;
                state = Mode.Leap;
                return;
            }
            motor.Move(Point(distance) + Vector3.down * grip - player.transform.position);
            if (Mathf.Abs(x) < .1f || (!ready && distance > .55f)) return;
            if (Physics.Raycast(player.transform.position + Vector3.up * .05f,Vector3.right * Mathf.Sign(x),2.2f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
            direction = Mathf.Sign(x);
            vertical = leapUp;
            spin -= direction * 30;
            player.transform.rotation = Quaternion.LookRotation(Vector3.right * direction);
            state = Mode.Leap;
        }

        void Leap(float dt)
        {
            var step = new Vector3(direction * leapSpeed,vertical + gravity * dt / 2,0) * dt;
            step.z = -player.transform.position.z;
            vertical += gravity * dt;
            var flags = motor.Move(step);
            if ((flags & CollisionFlags.Above) != 0) vertical = Mathf.Min(vertical,0);
            if (motor.isGrounded && vertical <= 0) Release();
        }
    }
}
