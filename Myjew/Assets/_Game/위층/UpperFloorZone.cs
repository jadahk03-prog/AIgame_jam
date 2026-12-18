using System.Collections;
using LightEscape.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightEscape.Core
{
    /// <summary>
    /// 옥상 끝 계단실(enterX)로 들어가면 어두워진 사이 건물 위층으로 바꾼다. 되돌아가면 옥상으로 돌린다.
    /// 사다리 아래 통로 끝(endX)에 닿으면 천천히 어두워지고 처음부터 다시 시작한다.
    /// </summary>
    public sealed class UpperFloorZone : MonoBehaviour
    {
        [SerializeField] GameObject content, entrance;
        [SerializeField] float enterX = 812.3f, leaveX = 810.5f, endX = 850;
        [SerializeField] Vector3 cameraOffset, cameraAngle;
        [SerializeField] float fieldOfView = 35, fadeSeconds = .35f, endSeconds = 3;
        [SerializeField] Color fogColor = Color.gray, sky, equator, ground;
        [SerializeField] float fogStart = 26, fogEnd = 95;

        PlayerController player;
        CinemachineCamera rig;
        CinemachineFollow follow;
        RooftopZone roof;
        Camera view;
        Image cover;
        bool inside, busy;

        // 옥상 상태
        Vector3 oldOffset;
        Quaternion oldAngle;
        LensSettings oldLens;
        Color oldFog, oldSky, oldEquator, oldGround;
        float oldStart, oldEnd;

        /// <summary>위층에 있거나 넘어가는 중이면 옥상 쪽은 아무것도 바꾸지 않는다.</summary>
        public bool Active => inside || busy;

        public void Configure(GameObject target, GameObject door, float end, Vector3 offset, Vector3 angle, Color fog, Color top, Color middle, Color bottom)
        {
            content = target;
            entrance = door;
            endX = end;
            cameraOffset = offset;
            cameraAngle = angle;
            fogColor = fog;
            sky = top;
            equator = middle;
            ground = bottom;
        }

        void Awake()
        {
            content.SetActive(false);
            entrance.SetActive(false);
        }

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            rig = FindFirstObjectByType<CinemachineCamera>();
            roof = FindFirstObjectByType<RooftopZone>();
            view = Camera.main;
            if (!player || !rig || !roof || !view) { enabled = false; return; }
            follow = rig.GetComponent<CinemachineFollow>();

            var canvas = new GameObject("어두워짐").AddComponent<Canvas>();
            canvas.transform.SetParent(transform,false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 51;
            cover = new GameObject("검은 화면").AddComponent<Image>();
            cover.transform.SetParent(canvas.transform,false);
            cover.raycastTarget = false;
            var area = cover.rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            SetCover(0);
        }

        void SetCover(float alpha)
        {
            cover.color = new Color(0,0,0,alpha);
            cover.enabled = alpha > 0;
        }

        void Update()
        {
            if (busy) return;
            if (!inside && entrance.activeSelf != roof.Inside) entrance.SetActive(roof.Inside);
            if (!roof.Inside) return;
            float x = player.transform.position.x;
            if (inside && x > endX) StartCoroutine(Finish());
            else if (inside ? x < leaveX : x > enterX) StartCoroutine(Switch());
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / seconds)
            {
                SetCover(Mathf.Lerp(from,to,t));
                yield return null;
            }
            SetCover(to);
        }

        IEnumerator Switch()
        {
            busy = true;
            yield return Fade(0,1,fadeSeconds);
            if (inside) Leave();
            else Enter();
            yield return null;
            yield return Fade(1,0,fadeSeconds * 2);
            busy = false;
        }

        IEnumerator Finish()
        {
            busy = true;
            yield return Fade(0,1,endSeconds);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex < 0
                ? SceneManager.GetActiveScene().name : SceneManager.GetActiveScene().path);
        }

        void Enter()
        {
            inside = true;
            oldOffset = follow.FollowOffset;
            oldAngle = rig.transform.rotation;
            oldLens = rig.Lens;
            oldFog = RenderSettings.fogColor;
            oldStart = RenderSettings.fogStartDistance;
            oldEnd = RenderSettings.fogEndDistance;
            oldSky = RenderSettings.ambientSkyColor;
            oldEquator = RenderSettings.ambientEquatorColor;
            oldGround = RenderSettings.ambientGroundColor;
            content.SetActive(true);
            entrance.SetActive(false);
            roof.Content.SetActive(false);
            var lens = oldLens;
            lens.FieldOfView = fieldOfView;
            Look(cameraOffset,Quaternion.Euler(cameraAngle),lens,fogColor,fogStart,fogEnd,sky,equator,ground);
        }

        void Leave()
        {
            inside = false;
            roof.Content.SetActive(true);
            entrance.SetActive(true);
            content.SetActive(false);
            Look(oldOffset,oldAngle,oldLens,oldFog,oldStart,oldEnd,oldSky,oldEquator,oldGround);
        }

        void Look(Vector3 offset, Quaternion angle, LensSettings lens, Color fog, float near, float far, Color top, Color middle, Color bottom)
        {
            RenderSettings.fogColor = view.backgroundColor = fog;
            RenderSettings.fogStartDistance = near;
            RenderSettings.fogEndDistance = far;
            RenderSettings.ambientSkyColor = top;
            RenderSettings.ambientEquatorColor = middle;
            RenderSettings.ambientGroundColor = bottom;
            follow.FollowOffset = offset;
            rig.Lens = lens;
            rig.transform.rotation = angle;
            rig.PreviousStateIsValid = false;
        }
    }
}
