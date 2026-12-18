using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    public sealed class PickupItem : MonoBehaviour
    {
        public enum Status { Ready, Carried, Flying, Dropped, Eaten }
        public Status State { get; private set; }
        [SerializeField] float tossTime = .38f, tossHeight = .45f, reach = .85f;
        Vector3 home, from, to;
        float elapsed;
        Transform visual;

        void Awake()
        {
            home = transform.position;
            visual = GetComponent<VisualSlot>().Visual;
        }

        void OnEnable() => GameEvents.OnPlayerCaught += ResetItem;
        void OnDisable() => GameEvents.OnPlayerCaught -= ResetItem;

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
            from = player.transform.position + Vector3.up * .8f;
            to = player.transform.position + player.transform.forward * reach;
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
