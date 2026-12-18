using LightEscape.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightEscape.Gimmicks
{
    /// <summary>
    /// 매달려 오르는 사슬·밧줄·배관(rigid는 흔들리지 않는다). 점프해서 닿으면 잡고, 점프(↑)를 누르고 있으면 오르고, 앉기(↓)는 내려가고, 좌우는 뛰어내린다.
    /// 가려는 쪽이 벽이면 뛰지 않으므로, 방향키와 점프를 같이 누르고 있으면 꼭대기에서 저절로 넘어간다.
    /// 이 오브젝트의 위치가 매단 지점이다. PlayerController는 매달린 동안만 잠시 끈다.
    /// </summary>
    public sealed class ClimbChain : MonoBehaviour
    {
        [SerializeField] float length = 8, climbSpeed = 2.2f, slideSpeed = 3.2f;
        [SerializeField] float leapSpeed = 4.8f, leapUp = 6.5f, gravity = -25, grip = 1.5f;
        [SerializeField] bool rigid;
        public void Configure(float value, bool fixedPipe = false)
        {
            length = value;
            rigid = fixedPipe;
        }
        public bool Holding => state == Mode.Hold;

        enum Mode { Idle, Hold, Leap }
        Mode state;
        PlayerController player;
        CharacterController motor;
        InputAction move, jump, crouch;
        float distance, angle, spin, cooldown, vertical, direction;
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
            if (state == Mode.Idle) TryGrab(x);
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
