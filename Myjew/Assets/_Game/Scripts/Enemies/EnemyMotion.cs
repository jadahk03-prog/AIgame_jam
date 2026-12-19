using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 경찰·경비·조련사·개 모델을 실제로 움직인 속도에 맞춰 걷고 뛰게 한다. 위치와 판정(Root)은 건드리지 않는다.
    // 사람은 발은 가는 쪽, 상체와 손전등은 보는 쪽을 향한다. 개는 DogHead의 방향을 목과 머리로 옮긴다.
    [DefaultExecutionOrder(110)]
    public sealed class EnemyMotion : MonoBehaviour
    {
        [SerializeField] float turnSpeed = 540;
        const float TeleportSpeed = 15;   // 다시 시작할 때 제자리로 옮겨지는 것은 걸음으로 치지 않는다
        static readonly int Speed = Animator.StringToHash("Speed"),
            Act = Animator.StringToHash("Act"), WalkRate = Animator.StringToHash("WalkRate"), RunRate = Animator.StringToHash("RunRate");

        // 고기에 몰린 개들이 한 점에 겹치지 않게 둘러서는 방향(옆모습이 먼저 보이는 순서)
        static readonly float[] Seats = { 90, -90, 45, -45, 135, -135 };
        const float SeatDistance = .82f;   // 몸 가운데에서 주둥이까지
        static readonly List<EnemyMotion> dogs = new();

        const float GrabRange = 2.2f;   // 이보다 가까이서 잡았을 때만 붙잡는 동작을 한다

        PatrolDog brain;
        PoliceSearcher police;
        GuardPatrol guard;
        DogHandler handler;
        PlayerController prey;
        float hold = 1;
        bool dog;
        Animator animator;
        Transform model, torch, dogHead, shoulder, elbow, wrist;
        Transform[] bones;
        float[] shares;
        Quaternion[] clean, written;
        Vector3 last, away;
        float smooth, yaw, nod, turn;

        void Awake()
        {
            var slot = GetComponent<VisualSlot>();
            animator = slot.Visual ? slot.Visual.GetComponentInChildren<Animator>(true) : null;
            if (!animator) { enabled = false; return; }
            // 화면 밖에서 뼈가 멈추면 아래의 상체 회전이 어긋나므로 항상 움직인다.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            model = animator.transform;
            dog = slot.Id == VisualId.Dog;
            if (dog)
            {
                brain = GetComponent<PatrolDog>();
                dogHead = slot.Visual.Find("DogHead");
                bones = new[] { Bone("neck"), Bone("head") };
                shares = new[] { .6f, .4f };
            }
            else
            {
                police = GetComponent<PoliceSearcher>();
                guard = GetComponent<GuardPatrol>();
                handler = GetComponent<DogHandler>();
                shoulder = Bone("Rarm");
                elbow = Bone("Relbow");
                wrist = Bone("Rwrist");
                bones = new[] { Bone("sp0"), Bone("sp1"), Bone("sp2"), Bone("sp3"), Bone("neck"), Bone("head"), shoulder, elbow, wrist };
                shares = new[] { .16f, .18f, .18f, .18f, .12f, .18f, 0, 0, 0 };
                torch = model.Find("손전등");
                if (torch) torch.gameObject.SetActive(true);
            }
            clean = new Quaternion[bones.Length];
            written = new Quaternion[bones.Length];
        }

        void OnEnable()
        {
            last = transform.position;
            smooth = 0;
            yaw = transform.eulerAngles.y;
            if (dog && !dogs.Contains(this)) dogs.Add(this);
            GameEvents.OnPlayerCaught += Grab;
            GameEvents.OnRespawn += LetGo;
        }

        void OnDisable()
        {
            dogs.Remove(this);
            GameEvents.OnPlayerCaught -= Grab;
            GameEvents.OnRespawn -= LetGo;
            prey = null;
        }

        void Grab(PlayerController player)
        {
            var gap = player.transform.position - transform.position;
            gap.y = 0;
            if (!dog && gap.sqrMagnitude < GrabRange * GrabRange) prey = player;
        }

        void LetGo(PlayerController player) => prey = null;

        bool Searching => police && police.State == PoliceSearcher.Mode.Search || guard && guard.Listening ||
            handler && handler.Partner && (handler.Partner.State == PatrolDog.Mode.Investigate ||
                handler.Partner.State == PatrolDog.Mode.Search);

        // 전용 동작 번호. 사람: 1 살피기, 2 붙잡기 / 개: 1 먹기, 2 짖기, 3 냄새맡기
        int CurrentAct(bool still)
        {
            if (!dog) return prey ? 2 : still && Searching ? 1 : 0;
            if (!brain) return 0;
            if (brain.State == PatrolDog.Mode.Eating) return 1;
            if (!still) return 0;
            return brain.State == PatrolDog.Mode.Alert ? 2 : brain.State == PatrolDog.Mode.Search ? 3 : 0;
        }

        bool AtMeat => brain && (brain.State == PatrolDog.Mode.Eating || brain.State == PatrolDog.Mode.Lured &&
            (brain.Target - transform.position).sqrMagnitude < 2.2f);

        // 같은 고기에 모인 개 가운데 몇 번째인지로 자리를 정한다. 판정 위치(Root)는 그대로 두고 모델만 물러선다.
        float Seat()
        {
            int index = 0;
            foreach (var other in dogs)
            {
                if (other == this) break;
                if (other.AtMeat && (other.brain.Target - brain.Target).sqrMagnitude < 1) index++;
            }
            return Seats[index % Seats.Length];
        }

        Transform Bone(string bone)
        {
            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                if (child.name == bone) return child;
            Debug.LogError($"{name}: 뼈 '{bone}'을 찾지 못했습니다.",this);
            return model;
        }

        static float Yaw(Vector3 v) => Mathf.Atan2(v.x,v.z) * Mathf.Rad2Deg;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt > 0) Walk(dt);
            model.rotation = Quaternion.Euler(0,yaw,0);
            if (dog) model.position = model.parent.position + away;

            // 애니메이터가 이번 프레임에 뼈를 새로 쓰지 않았으면 지난번에 더한 회전을 먼저 뺀다.
            for (int i = 0; i < bones.Length; i++)
                if (bones[i].localRotation == written[i]) bones[i].localRotation = clean[i];
                else clean[i] = bones[i].localRotation;
            for (int i = 0; i < bones.Length; i++)
            {
                if (shares[i] <= 0) continue;
                bones[i].rotation = Quaternion.AngleAxis(turn * shares[i],Vector3.up) *
                    Quaternion.AngleAxis(nod * shares[i],model.right) * bones[i].rotation;
            }
            if (torch) HoldTorch();
            for (int i = 0; i < bones.Length; i++) written[i] = bones[i].localRotation;
        }

        void Walk(float dt)
        {
            var step = transform.position - last;
            last = transform.position;
            step.y = 0;
            float now = step.magnitude / dt;
            if (now > TeleportSpeed)
            {
                now = smooth = 0;
                away = Vector3.zero;
                yaw = transform.eulerAngles.y;
            }
            smooth = Mathf.Lerp(smooth,now,1 - Mathf.Exp(-16 * dt));
            animator.SetFloat(Speed,smooth);
            animator.SetFloat(WalkRate,Mathf.Clamp(now / (dog ? 1.1f : 1.3f),.4f,2.4f));
            animator.SetFloat(RunRate,Mathf.Clamp(now / (dog ? 4.5f : 2.65f),.6f,2.2f));

            int act = CurrentAct(smooth < .35f);
            animator.SetInteger(Act,act);
            hold = Mathf.MoveTowards(hold,prey ? 0 : 1,8 * dt);

            var facing = prey ? prey.transform.position - transform.position : transform.forward;
            facing = Vector3.ProjectOnPlane(facing,Vector3.up);
            float look = facing.sqrMagnitude > .0001f ? Yaw(facing) : yaw;
            if (!(dog && AtMeat)) yaw = Mathf.MoveTowardsAngle(yaw,now > .15f ? Yaw(step) : look,turnSpeed * dt);

            bool eating = dog && AtMeat;
            var seat = Vector3.zero;
            if (eating)
            {
                look = Seat();
                yaw = Mathf.MoveTowardsAngle(yaw,look,turnSpeed * dt);
                seat = Quaternion.Euler(0,look,0) * Vector3.back * SeatDistance;
            }
            away = Vector3.MoveTowards(away,seat,3.5f * dt);

            float wantTurn = Mathf.Clamp(Mathf.DeltaAngle(yaw,look),-85,85), wantNod = 0;
            if (dog && dogHead)
            {
                var aim = dogHead.forward;
                wantTurn = eating ? 0 : Mathf.Clamp(Mathf.DeltaAngle(yaw,Yaw(aim)),-85,85);
                // 발자국을 쫓아 뛰는 동안에는 코를 낮춘다. 멈춰서 먹고 냄새 맡는 자세는 동작에 들어 있다.
                wantNod = act == 0 && brain && brain.State == PatrolDog.Mode.Search ? 34 : 0;
            }
            float ease = 1 - Mathf.Exp(-12 * dt);
            turn = Mathf.Lerp(turn,wantTurn,ease);
            nod = Mathf.Lerp(nod,wantNod,ease);
        }

        // 오른손으로 손전등을 들어 보는 쪽을 비춘다.
        void HoldTorch()
        {
            var ahead = Quaternion.Euler(0,yaw + turn,0);
            var aim = ahead * Quaternion.Euler(10,0,0);
            var hand = shoulder.position + ahead * new Vector3(-.06f,-.2f,.4f);
            float upper = Vector3.Distance(shoulder.position,elbow.position), lower = Vector3.Distance(elbow.position,wrist.position);
            var to = hand - shoulder.position;
            float reach = Mathf.Min(to.magnitude,(upper + lower) * .98f);
            to.Normalize();
            // 팔꿈치는 아래로 굽힌다.
            float along = (upper * upper + reach * reach - lower * lower) / (2 * reach);
            var bend = Vector3.ProjectOnPlane(ahead * new Vector3(.35f,-1,-.2f),to).normalized;
            var joint = shoulder.position + to * along + bend * Mathf.Sqrt(Mathf.Max(0,upper * upper - along * along));
            Quaternion free = shoulder.rotation, bent = elbow.localRotation;
            shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position,joint - shoulder.position) * shoulder.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position,shoulder.position + to * reach - elbow.position) * elbow.rotation;
            shoulder.rotation = Quaternion.Slerp(free,shoulder.rotation,hold);
            elbow.localRotation = Quaternion.Slerp(bent,elbow.localRotation,hold);
            torch.SetPositionAndRotation(wrist.position + aim * new Vector3(0,-.02f,.1f),aim);
        }
    }
}
