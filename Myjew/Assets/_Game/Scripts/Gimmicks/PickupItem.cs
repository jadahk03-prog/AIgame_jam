using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 고기: 지나가면 자동으로 줍고 F로 던진다. 진행 방향의 반대쪽(뒤)으로 포물선을 그리며 날아간다.
    public sealed class PickupItem : MonoBehaviour
    {
        public enum Status { Ready, Carried, Flying, Dropped, Eaten }
        public Status State { get; private set; }
        [SerializeField] float tossTime = .62f, tossHeight = 1.1f, reach = 3.6f;
        static readonly List<PickupItem> all = new();
        public static IReadOnlyList<PickupItem> All => all;
        Vector3 home, from, to;
        float elapsed;
        Transform visual;

        void Awake()
        {
            home = transform.position;
            visual = GetComponent<VisualSlot>().Visual;
        }

        void OnEnable()
        {
            all.Add(this);
            GameEvents.OnPlayerCaught += ResetItem;
        }

        void OnDisable()
        {
            all.Remove(this);
            GameEvents.OnPlayerCaught -= ResetItem;
        }

        void ResetItem(PlayerController player)
        {
            State = Status.Ready;
            transform.position = home;
            visual.gameObject.SetActive(true);
        }

        public void Take()
        {
            State = Status.Carried;
            visual.gameObject.SetActive(false);
        }

        public void Throw(PlayerController player)
        {
            State = Status.Flying;
            from = player.transform.position + Vector3.up * .9f;
            var back = -player.transform.forward;
            back.y = 0;
            to = player.transform.position + back.normalized * reach;
            if (Physics.Raycast(to + Vector3.up * 1.5f,Vector3.down,out var ground,4,
                    Physics.DefaultRaycastLayers & ~(1 << GameLayers.Player),QueryTriggerInteraction.Ignore))
                to.y = ground.point.y;
            elapsed = 0;
            transform.position = from;
            visual.gameObject.SetActive(true);
        }

        void Update()
        {
            if (State != Status.Flying) return;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / tossTime);
            transform.position = Vector3.Lerp(from,to,t) + Vector3.up * (4*t*(1-t)*tossHeight);
            if (t >= 1) State = Status.Dropped;
        }

        public void Consume()
        {
            State = Status.Eaten;
            visual.gameObject.SetActive(false);
        }
    }
}
