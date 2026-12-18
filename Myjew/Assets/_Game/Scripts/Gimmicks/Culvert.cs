using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    public sealed class Culvert : MonoBehaviour
    {
        [SerializeField] SearchLight tower;
        [SerializeField] Light alarm;
        [SerializeField] float approach = 5, flashRate = 2.5f;
        PlayerController player;
        float entrance, exit;

        public void Configure(Light beacon) => alarm = beacon;
        public void Link(SearchLight light) => tower = light;

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            var roof = GetComponent<BoxCollider>().bounds;
            entrance = roof.min.x;
            exit = roof.max.x;
        }

        void OnDisable()
        {
            if (tower) tower.SweepSpeed = 1;
            if (alarm) alarm.enabled = false;
        }

        void Update()
        {
            float x = player.transform.position.x;
            bool active = x >= entrance - approach && x < exit && player.State != PlayerState.Dead;
            tower.SweepSpeed = active ? 2 : 1;
            alarm.enabled = active && Mathf.Repeat(Time.time * flashRate,1) < .5f;
        }
    }
}
