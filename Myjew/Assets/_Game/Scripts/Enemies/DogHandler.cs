using LightEscape.Detection;
using UnityEngine;

namespace LightEscape.Enemies
{
    public sealed class DogHandler : MonoBehaviour
    {
        [SerializeField] float speed = 3.5f, lightDepth = 26, height = 8;
        [SerializeField] PatrolDog dog;
        [SerializeField] bool patrolLight;
        public void EnablePatrolLight() => patrolLight = true;
        public PatrolDog Partner => dog;
        // 머리 위 빨간 느낌표: 개가 의심·추적 중이거나 손전등에 플레이어가 비치는 동안
        public bool Suspicious => (dog && (dog.State == PatrolDog.Mode.Alert || dog.State == PatrolDog.Mode.Investigate ||
            dog.State == PatrolDog.Mode.Search)) || (lamp && lamp.isActiveAndEnabled && lamp.SeesPlayer);
        public void Link(PatrolDog partner) => dog = partner;
        SearchLight lamp;
        Vector3 home;
        float beamX;

        void Awake()
        {
            home = transform.position;
            beamX = home.x;
            if (!dog) dog = FindFirstObjectByType<PatrolDog>();
            lamp = GetComponentInChildren<SearchLight>(true);
        }

        void Update()
        {
            bool searching = dog.State == PatrolDog.Mode.Investigate || dog.State == PatrolDog.Mode.Search;
            if (patrolLight)
            {
                PatrolWithLight(searching);
                return;
            }
            if (dog.State == PatrolDog.Mode.Alert)
            {
                lamp.gameObject.SetActive(false);
                transform.forward = dog.Target - transform.position;
                return;
            }
            var goal = searching ? dog.transform.position + new Vector3(-1,0,2.5f)
                : dog.State == PatrolDog.Mode.Idle ? dog.transform.position + Vector3.right : home;
            goal.z = Mathf.Min(home.z,goal.z);
            goal = PatrolDog.Detour(transform.position,goal,.3f);
            transform.position = Vector3.MoveTowards(transform.position,goal,speed * Time.deltaTime);
            if (Mathf.Abs(goal.x - transform.position.x) > .01f)
                transform.forward = Vector3.right * Mathf.Sign(goal.x - transform.position.x);
            // 손전등 판정은 조련사의 위치를 따라 뒤쪽 저각 광원에서 투사한다.
            lamp.transform.position = new Vector3(transform.position.x,height,lightDepth);
            lamp.transform.forward = dog.Target - lamp.transform.position;
            lamp.gameObject.SetActive(searching);
        }

        void PatrolWithLight(bool searching)
        {
            bool distracted = dog.State == PatrolDog.Mode.Lured || dog.State == PatrolDog.Mode.Eating;
            var goal = home;
            if (searching || dog.State == PatrolDog.Mode.Idle)
                goal.x = dog.transform.position.x + 1;
            if (searching) goal.z = 12;
            goal = PatrolDog.Detour(transform.position,goal,.3f);
            transform.position = Vector3.MoveTowards(transform.position,goal,speed*Time.deltaTime);
            float scan = Mathf.Sin(Time.time * .55f + home.x) * 5.5f;
            float x = searching || dog.State == PatrolDog.Mode.Alert ? dog.Target.x : transform.position.x + scan;
            beamX = Mathf.MoveTowards(beamX,x,Time.deltaTime * (searching ? 3 : 2.5f));
            var aim = new Vector3(beamX,.48f,0);
            if (distracted) aim = dog.Target;
            var hand = transform.position + Vector3.up * 1.27f;
            transform.forward = Vector3.ProjectOnPlane(aim-hand,Vector3.up).normalized;
            lamp.transform.position = hand + transform.forward * .76f;
            lamp.transform.forward = aim - lamp.transform.position;
            lamp.gameObject.SetActive(!distracted && dog.State != PatrolDog.Mode.Return);
        }
    }
}
