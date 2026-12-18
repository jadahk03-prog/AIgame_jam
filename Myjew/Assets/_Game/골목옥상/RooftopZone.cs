using System.Collections;
using LightEscape.CameraRig;
using LightEscape.Gimmicks;
using LightEscape.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightEscape.Core
{
    /// <summary>
    /// 도시 끝 창고 문(doorX)으로 들어가면 화면이 잠깐 어두워진 사이 창고 안(enterX)으로 옮기고 골목·옥상 구간으로 시점과 분위기를 바꾼다.
    /// 되돌아가면 원래대로 돌린다. 위층이 이어져 있지 않으면 옥상 끝(endX)에서 천천히 어두워지고 처음부터 다시 시작한다.
    /// </summary>
    public sealed class RooftopZone : MonoBehaviour
    {
        [SerializeField] GameObject content;
        [SerializeField] float doorX = 598.6f, enterX = 652.5f, leaveX = 650.5f, endX = 812;
        [SerializeField] Vector3 cameraOffset, cameraAngle;
        [SerializeField] float fieldOfView = 35, fadeSeconds = .35f, endSeconds = 3;
        [SerializeField] Color fogColor = Color.gray;
        [SerializeField] float fogStart = 21, fogEnd = 92;
        [SerializeField] Color sky, equator, ground;

        PlayerController player;
        CinemachineCamera rig;
        CinemachineFollow follow;
        CameraDip dip;
        UpperFloorZone upper;
        ForestAtmosphere atmosphere;
        WindGust wind;
        GameObject mainland;
        Light moon;
        Camera view;
        Image cover;
        bool inside, busy;

        // 바꾸기 전 상태
        Vector3 oldOffset, oldDamping;
        Quaternion oldAngle;
        LensSettings oldLens;
        float oldDensity;
        FogMode oldMode;
        AmbientMode oldAmbient;
        Color oldFog, oldBack, oldSky, oldEquator, oldGround, oldLight;

        public bool Inside => inside;
        public GameObject Content => content;

        public void Configure(GameObject target, Vector3 offset, Vector3 angle, Color fog, Color top, Color middle, Color bottom)
        {
            content = target;
            cameraOffset = offset;
            cameraAngle = angle;
            fogColor = fog;
            sky = top;
            equator = middle;
            ground = bottom;
        }

        void Awake() => content.SetActive(false);

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            rig = FindFirstObjectByType<CinemachineCamera>();
            view = Camera.main;
            if (!player || !rig || !view) { enabled = false; return; }
            follow = rig.GetComponent<CinemachineFollow>();
            gameObject.AddComponent<AutoHop>();
            dip = rig.GetComponent<CameraDip>();
            atmosphere = FindFirstObjectByType<ForestAtmosphere>();
            wind = FindFirstObjectByType<WindGust>();
            upper = FindFirstObjectByType<UpperFloorZone>();
            mainland = GameObject.Find("본토 맵");
            moon = RenderSettings.sun;

            var canvas = new GameObject("어두워짐").AddComponent<Canvas>();
            canvas.transform.SetParent(transform,false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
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
            if (busy || (upper && upper.Active)) return;
            float x = player.transform.position.x;
            if (inside && x > endX && !upper) StartCoroutine(Finish());
            else if (inside ? x < leaveX : x > doorX) StartCoroutine(Switch());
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

        // 도시와 골목은 서로 떨어져 있다. 화면이 검을 때만 옮긴다.
        void Put(float x)
        {
            var motor = player.GetComponent<CharacterController>();
            bool on = motor.enabled;
            motor.enabled = false;
            var p = player.transform.position;
            player.transform.position = new Vector3(x,p.y,p.z);
            motor.enabled = on;
        }

        void Enter()
        {
            inside = true;
            if (player.transform.position.x < enterX) Put(enterX + .3f);
            // 먼저 끄면 안개 농도와 달 방향이 원래 값으로 돌아온다.
            if (atmosphere) atmosphere.enabled = false;
            if (dip) dip.enabled = false;
            if (wind)
            {
                wind.enabled = false;
                wind.GetComponent<ParticleSystem>().Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            oldOffset = follow.FollowOffset;
            oldDamping = follow.TrackerSettings.PositionDamping;
            oldAngle = rig.transform.rotation;
            oldLens = rig.Lens;
            oldBack = view.backgroundColor;
            oldMode = RenderSettings.fogMode;
            oldFog = RenderSettings.fogColor;
            oldDensity = RenderSettings.fogDensity;
            oldAmbient = RenderSettings.ambientMode;
            oldSky = RenderSettings.ambientSkyColor;
            oldEquator = RenderSettings.ambientEquatorColor;
            oldGround = RenderSettings.ambientGroundColor;
            oldLight = RenderSettings.ambientLight;

            content.SetActive(true);
            if (mainland) mainland.SetActive(false);
            if (moon) moon.enabled = false;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.fogColor = view.backgroundColor = fogColor;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            var lens = oldLens;
            lens.FieldOfView = fieldOfView;
            lens.FarClipPlane = 500;
            SetCamera(cameraOffset,new Vector3(.35f,.6f,0),Quaternion.Euler(cameraAngle),lens);
        }

        void Leave()
        {
            inside = false;
            if (player.transform.position.x > doorX) Put(doorX - 1.5f);
            if (mainland) mainland.SetActive(true);
            content.SetActive(false);
            if (moon) moon.enabled = true;
            RenderSettings.fogMode = oldMode;
            RenderSettings.fogColor = oldFog;
            RenderSettings.fogDensity = oldDensity;
            RenderSettings.ambientMode = oldAmbient;
            RenderSettings.ambientSkyColor = oldSky;
            RenderSettings.ambientEquatorColor = oldEquator;
            RenderSettings.ambientGroundColor = oldGround;
            RenderSettings.ambientLight = oldLight;
            view.backgroundColor = oldBack;
            SetCamera(oldOffset,oldDamping,oldAngle,oldLens);
            if (dip) dip.enabled = true;
            if (atmosphere) atmosphere.enabled = true;
            if (wind)
            {
                wind.enabled = true;
                wind.GetComponent<ParticleSystem>().Play();
            }
        }

        void SetCamera(Vector3 offset, Vector3 damping, Quaternion angle, LensSettings lens)
        {
            follow.FollowOffset = offset;
            var tracker = follow.TrackerSettings;
            tracker.PositionDamping = damping;
            follow.TrackerSettings = tracker;
            rig.Lens = lens;
            view.farClipPlane = lens.FarClipPlane;
            rig.transform.rotation = angle;
            rig.PreviousStateIsValid = false;
        }
    }
}
