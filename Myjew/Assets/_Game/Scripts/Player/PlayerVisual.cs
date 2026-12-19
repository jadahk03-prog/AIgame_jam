using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Gimmicks;
using UnityEngine;

namespace LightEscape.Player
{
    [RequireComponent(typeof(PlayerController), typeof(VisualSlot))]
    public sealed class PlayerVisual : MonoBehaviour
    {
        PlayerController player;
        CharacterController motor;
        Transform visual;
        Animator animator;
        const int Knots = 8;
        [SerializeField, Min(.01f)] float linkLength = .115f;
        [SerializeField, Min(0)] float scarfGravity = 12;
        [SerializeField, Min(0)] float scarfDrag = 9;
        readonly Vector3[] knots = new Vector3[Knots], previous = new Vector3[Knots];
        LineRenderer scarf;
        readonly Dictionary<string, AnimatorControllerParameterType> parameters = new();
        bool caught, respawned;
        PickupItem meat;
        // 던지기는 달리는 다리 위에 상체만 덧입힌다. 끝나면 층의 세기를 0으로 돌려 다른 동작을 막지 않는다.
        const float ThrowSeconds = .667f;
        float throwing = 1;
        // 배에 매달렸을 때 물살 세기(0 = 배가 멈춤, 1 = 다 빨라짐)
        const float FullCurrentSpeed = 5;
        float current, boatDistance;
        public float Alert { get; set; }

        void Awake()
        {
            player = GetComponent<PlayerController>();
            motor = GetComponent<CharacterController>();
            visual = GetComponent<VisualSlot>().Visual;
            if (!visual) return;
            scarf = visual.Find("Collar/ScarfTail")?.GetComponent<LineRenderer>();
            foreach (var candidate in visual.GetComponentsInChildren<Animator>())
            {
                if (!candidate.enabled || !candidate.runtimeAnimatorController) continue;
                animator = candidate;
                animator.applyRootMotion = false;
                foreach (var parameter in animator.parameters)
                    parameters[parameter.name] = parameter.type;
                break;
            }
        }

        void OnEnable() => GameEvents.OnRespawn += Respawned;
        void OnDisable() => GameEvents.OnRespawn -= Respawned;
        void Respawned(PlayerController who) => respawned = true;

        // 전용 동작 번호. 0이면 서기·달리기·앉기·매달리기처럼 원래 조건으로 고른다.
        int Act(PlayerState state)
        {
            if (state == PlayerState.Dead) return respawned ? 0 : 5;
            if (state == PlayerState.Hide) return 1;
            if (player.Cutters && player.Cutters.IsCutting) return 4;
            return player.Pushing ? 3 : 0;
        }

        void UpdateActs(PlayerState state)
        {
            if (state != PlayerState.Dead) respawned = false;
            if (!Has("Act", AnimatorControllerParameterType.Int)) return;
            animator.SetInteger("Act", Act(state));
            if (player.Cutters) animator.SetFloat("Snip", player.Cutters.Snip);
            if (meat && !player.Meat && meat.State == PickupItem.Status.Flying) throwing = 0;
            meat = player.Meat;
            int upper = animator.GetLayerIndex("상체");
            if (upper < 0) return;
            if (throwing == 0) animator.Play("던지기", upper, 0);
            throwing = state == PlayerState.Dead ? 1 : Mathf.Min(1, throwing + Time.deltaTime / ThrowSeconds);
            animator.SetLayerWeight(upper, Mathf.Clamp01(Mathf.Min(throwing / .12f, (1 - throwing) / .22f)));
        }

        bool Has(string name, AnimatorControllerParameterType type) =>
            parameters.TryGetValue(name, out var actual) && actual == type;

        void SetBool(string name, bool value)
        {
            if (Has(name, AnimatorControllerParameterType.Bool)) animator.SetBool(name, value);
        }

        void LateUpdate()
        {
            if (!visual) return;
            var state = player.State;
            bool low = state == PlayerState.Crouch || state == PlayerState.Crawl ||
                state == PlayerState.Hide || state == PlayerState.Buried;
            visual.localPosition = state == PlayerState.Buried ? Vector3.down * .75f :
                state == PlayerState.Hide ? Vector3.forward * .075f : Vector3.zero;
            visual.localRotation = state == PlayerState.Hide ?
                Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(
                    -LightEscape.Core.RailFrame.DepthOf(player.RailDirection)) *
                    Quaternion.Euler(animator && Has("Act", AnimatorControllerParameterType.Int) ? 0 : -10,0,0) : Quaternion.identity;
            // 줄 아래: 등이 바닥을 향하게 누워 매달린 자세. 머리는 진행 방향, 손(들어 올린 팔)은 앞쪽 줄을 잡는다.
            if (state == PlayerState.Rope)
            {
                visual.localPosition = new Vector3(0, .15f, -.9f);
                visual.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            }
            if (!animator || !Has("IsCrouching", AnimatorControllerParameterType.Bool))
                visual.localScale = low ? new Vector3(1, .5f, 1) : Vector3.one;
            if (scarf)
            {
                scarf.enabled = state != PlayerState.Buried;
                if (scarf.enabled) SimulateScarf(low);
            }
            if (!animator) return;
            UpdateActs(state);

            if (Has("Speed", AnimatorControllerParameterType.Float))
                animator.SetFloat("Speed", Mathf.Abs(Vector3.Dot(motor.velocity, player.RailDirection)));
            SetBool("IsCrouching", low);
            SetBool("IsHiding", state == PlayerState.Hide);
            SetBool("IsBuried", state == PlayerState.Buried);
            SetBool("IsCrawling", state == PlayerState.Crawl);
            SetBool("IsHanging", state == PlayerState.Hang || state == PlayerState.Climb || state == PlayerState.Rope);
            SetBool("IsUnderwater", state == PlayerState.Underwater);
            SetBool("IsOnBoat", state == PlayerState.Hang || state == PlayerState.Underwater);
            UpdateCurrent();
            SetBool("IsGrounded", motor.isGrounded);
            if (Has("Alert", AnimatorControllerParameterType.Float)) animator.SetFloat("Alert", Alert);
            else SetBool("Alert", Alert > 0);
            bool dead = state == PlayerState.Dead;
            if (dead && !caught && Has("Caught", AnimatorControllerParameterType.Trigger))
                animator.SetTrigger("Caught");
            caught = dead;
        }

        // 배가 빨라질수록 허리와 다리가 물살에 더 쓸린다.
        void UpdateCurrent()
        {
            if (!Has("Current", AnimatorControllerParameterType.Float)) return;
            var boat = player.Boat;
            float dt = Time.deltaTime;
            float target = 0;
            if (boat && dt > 0) target = Mathf.Clamp01((boat.Distance - boatDistance) / dt / FullCurrentSpeed);
            boatDistance = boat ? boat.Distance : 0;
            current = Mathf.MoveTowards(current, target, dt * 1.2f);
            animator.SetFloat("Current", current);
            // 잠수한 깊이만큼 자세를 섞어, 내려가고 올라올 때 몸이 튀지 않게 한다.
            if (boat && Has("Dive", AnimatorControllerParameterType.Float))
                animator.SetFloat("Dive", Mathf.InverseLerp(boat.HangPoint(0, 0).y, boat.HangPoint(0, 1).y, transform.position.y));
        }

        void SimulateScarf(bool low)
        {
            var anchor = scarf.transform.position;
            float length = linkLength * (low ? .65f : 1);
            var back = -transform.forward;
            if (scarf.positionCount != Knots || (anchor - knots[0]).sqrMagnitude > 1)
            {
                scarf.positionCount = Knots;
                for (int i = 0; i < Knots; i++)
                    previous[i] = knots[i] = anchor + back * (length * i);
            }

            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0) return;
            int steps = Mathf.CeilToInt(dt * 90);
            dt /= steps;
            float speed = Mathf.Abs(Vector3.Dot(motor.velocity, player.RailDirection));
            var force = Vector3.down * scarfGravity + back * (speed * scarfDrag + 1.5f);
            var start = knots[0];
            for (int step = 1; step <= steps; step++)
            {
                knots[0] = Vector3.Lerp(start, anchor, step / (float)steps);
                for (int i = 1; i < Knots; i++)
                {
                    var current = knots[i];
                    knots[i] += (current - previous[i]) * Mathf.Exp(-6 * dt) + force * (dt * dt);
                    previous[i] = current;
                }
                for (int pass = 0; pass < 6; pass++)
                for (int i = 1; i < Knots; i++)
                {
                    var delta = knots[i] - knots[i - 1];
                    var error = delta - delta.normalized * length;
                    if (i > 1) knots[i - 1] += error * .5f;
                    knots[i] -= error * (i == 1 ? 1 : .5f);
                    knots[i].y = Mathf.Max(knots[i].y, transform.position.y + .06f);
                }
            }
            scarf.SetPositions(knots);
        }
    }
}
