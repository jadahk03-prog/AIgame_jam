using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 철조망 절단: 절단기를 주워 철조망 앞에서 스페이스를 연타하면 게이지가 차고, 가득 차면 잘린다.
    // 손을 멈추면 게이지가 천천히 줄어들고, 좌우로 움직이면 절단을 멈춘다.
    [RequireComponent(typeof(BoxCollider), typeof(VisualSlot))]
    public sealed class FenceExit : MonoBehaviour
    {
        [SerializeField] Transform cutters;
        [SerializeField] Light spark;
        [SerializeField, Min(1)] int pressesNeeded = 6;
        [SerializeField] float decayPerSecond = .08f;
        [SerializeField] float pickupRadius = 1.05f;
        [SerializeField] float reach = 2.45f;
        [SerializeField] float noiseRadius = 8;
        BoxCollider barrier;
        Transform mesh;
        Vector3 toolStart;
        Quaternion toolRotation;
        PlayerController holder;
        float progress, snip;

        public bool IsCutting { get; private set; }
        public bool Open { get; private set; }
        public float Progress => progress;
        public float Snip => snip;   // 1: 방금 눌러 날을 오므림, 0: 벌림
        public bool InReach => holder && !Open &&
            Mathf.Abs(holder.transform.position.x - transform.position.x) <= reach;

        public void Configure(Light flash) => spark = flash;
        public void Link(Transform tool) => cutters = tool;

        void Awake()
        {
            barrier = GetComponent<BoxCollider>();
            mesh = GetComponent<VisualSlot>().Visual;
            if (!cutters) return;
            toolStart = cutters.position;
            toolRotation = cutters.rotation;
        }

        void OnEnable() => GameEvents.OnPlayerCaught += ResetExit;
        void OnDisable() => GameEvents.OnPlayerCaught -= ResetExit;

        void ResetExit(PlayerController player)
        {
            if (!cutters) return;
            holder = null;
            progress = snip = 0;
            IsCutting = Open = false;
            mesh.localScale = Vector3.one;
            barrier.enabled = true;
            spark.enabled = false;
            cutters.SetPositionAndRotation(toolStart,toolRotation);
            cutters.gameObject.SetActive(true);
        }

        public bool TryCollect(PlayerController player)
        {
            if (!cutters || Open || holder || Mathf.Abs(player.transform.position.x-toolStart.x) > pickupRadius)
                return false;
            holder = player;
            cutters.gameObject.SetActive(false);
            return true;
        }

        // 첫 스페이스: 절단 자세를 잡고 한 번 자른다(쇳소리).
        public bool TryCut()
        {
            if (!InReach || IsCutting) return false;
            IsCutting = true;
            cutters.gameObject.SetActive(true);
            NoiseSystem.Emit(transform.position,noiseRadius);
            Mash();
            return true;
        }

        public void Mash()
        {
            if (!IsCutting || Open) return;
            progress = Mathf.Min(1,progress + 1f / pressesNeeded);
            snip = 1;
            LightEscape.Audio.GameAudio.Play(LightEscape.Audio.Cue.FenceSnip,transform.position);
        }

        public void StopCutting()
        {
            IsCutting = false;
            spark.enabled = false;
            cutters.gameObject.SetActive(false);
        }

        void Update()
        {
            if (Open || !holder) return;
            if (!IsCutting)
            {
                progress = Mathf.Max(0,progress - decayPerSecond * Time.deltaTime);
                return;
            }
            if (progress < 1) progress = Mathf.Max(0,progress - decayPerSecond * Time.deltaTime);
            snip = Mathf.MoveTowards(snip,0,Time.deltaTime * 7);
            var hand = holder.transform.position + new Vector3(.3f,1,-.22f);
            var contact = transform.position + new Vector3(-.12f,1.12f,-.38f);
            contact.x = Mathf.Min(contact.x,hand.x + .34f);   // 철조망에서 떨어져 있어도 손에 들려 있게
            cutters.position = Vector3.Lerp(hand,contact,.75f + .25f * snip);
            // 누를 때마다 날을 오므린다.
            cutters.rotation = Quaternion.Euler(0,0,Mathf.Lerp(-55,-105,snip));
            spark.enabled = snip > .5f;
            float drop = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,progress));
            mesh.localScale = new Vector3(1,1-.985f*drop,1);
            if (progress < 1) return;
            barrier.enabled = false;
            cutters.gameObject.SetActive(false);
            spark.enabled = false;
            IsCutting = false;
            Open = true;
            LightEscape.Audio.GameAudio.Play(LightEscape.Audio.Cue.FenceOpen,transform.position);
        }
    }
}
