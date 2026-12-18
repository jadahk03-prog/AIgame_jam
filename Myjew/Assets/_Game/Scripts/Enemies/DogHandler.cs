using LightEscape.Detection;
using UnityEngine;

namespace LightEscape.Enemies
{
    public sealed class DogHandler : MonoBehaviour
    {
        [SerializeField] float speed = 3.5f, lightDepth = 26, height = 8;
        PatrolDog dog;
        SearchLight lamp;
        Vector3 home;

        void Awake()
        {
            home = transform.position;
            dog = FindFirstObjectByType<PatrolDog>();
            lamp = GetComponentInChildren<SearchLight>(true);
        }

        void Update()
        {
            bool searching = dog.State == PatrolDog.Mode.Investigate || dog.State == PatrolDog.Mode.Search;
            if (dog.State == PatrolDog.Mode.Alert)
            {
                lamp.gameObject.SetActive(false);
                transform.forward = dog.Target - transform.position;
                return;
            }
            var goal = searching ? dog.transform.position + new Vector3(-1,0,2.5f)
                : dog.State == PatrolDog.Mode.Idle ? dog.transform.position + Vector3.right : home;
            goal.z = Mathf.Min(home.z,goal.z);
            transform.position = Vector3.MoveTowards(transform.position,goal,speed * Time.deltaTime);
            if (Mathf.Abs(goal.x - transform.position.x) > .01f)
                transform.forward = Vector3.right * Mathf.Sign(goal.x - transform.position.x);
            // 손전등 판정은 조련사의 위치를 따라 뒤쪽 저각 광원에서 투사한다.
            lamp.transform.position = new Vector3(transform.position.x,height,lightDepth);
            lamp.transform.forward = dog.Target - lamp.transform.position;
            lamp.gameObject.SetActive(searching);
        }
    }
}
