using LightEscape.Detection;
using LightEscape.Core;
using LightEscape.Enemies;
using LightEscape.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LightEscape.UI
{
    [DefaultExecutionOrder(100)]
    public sealed class HudController : MonoBehaviour
    {
        [SerializeField] float warningThreshold = .8f;
        [SerializeField] Color normal = new Color32(242,207,114,255);
        [SerializeField] Color warning = new Color32(224,122,95,255);
        ExposureMeter meter;
        Image gauge, eyeImage;
        [SerializeField] Color safe = new Color32(230,220,192,255);
        Sprite eye, ring;
        PlayerController player;
        readonly System.Collections.Generic.List<(PatrolDog dog, Image alert, Image suspicion, Image outline)> indicators = new();
        Sprite alertIcon, suspicionIcon;
        Camera view;
        Image frost, meat, cover;
        Image hint, dropMeat, dropKey;
        Image toolIcon, spaceKey;
        Image cutTrack, cutFill;
        float hintUntil;
        bool jumpHint;
        LightEscape.Gimmicks.BreathMeter breath;
        Image lungFill, lungTrack;
        readonly System.Collections.Generic.List<(CitizenWalker citizen, Image alert, Image fill, Image outline)> citizenMarks = new();
        readonly System.Collections.Generic.List<(PoliceSearcher police, Image alert)> policeMarks = new();
        // 사람 감시자(교도관·탈옥 경비대·개 조련사·경찰): 의심하거나 플레이어를 비추는 동안 머리 위 빨간 느낌표
        readonly System.Collections.Generic.List<(System.Func<bool> active, Transform body, Image alert)> watcherMarks = new();
        static readonly Color alarmRed = new(.93f,.2f,.18f,1);
        Image siren;
        // 게임 시작 안내: A·D 키캡(좌우 이동) → 조금 걸으면 S 키캡(숙이기). 한 번 배우면 다시 안 뜬다.
        Image keyA, keyD, keyS, arrowLeft, arrowRight, arrowDown;
        int introStep;
        float introStartX, introTimer;
        bool introStarted;
        float sirenLevel;
        // 처음 보트에 매달렸을 때 / 처음 눈 더미에 들어갔을 때, 숙이기를 할 때까지 ↓를 보여준다.
        bool boatTaught, snowTaught;
        Image coldFace, coldTrack, coldTimer;

        void OnEnable() => GameEvents.OnHint += ShowHint;
        void OnDisable() => GameEvents.OnHint -= ShowHint;

        void ShowHint(Vector2 direction)
        {
            hintUntil = Time.time + 1.5f;
            // 점프가 없어졌으므로 ↑ 안내(사다리)에도 스페이스 키는 함께 띄우지 않는다.
            jumpHint = false;
            hint.rectTransform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);
        }

        public static ScreenFade Create(ExposureMeter meter)
        {
            var root = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.matchWidthOrHeight = .5f;
            var hud = root.AddComponent<HudController>();
            hud.meter = meter;
            return hud.Build();
        }

        Image ImageAt(string label, Sprite sprite, float size, Color tint)
        {
            var image = new GameObject(label, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(transform, false);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = new Vector2(-110,-108);
            rect.sizeDelta = Vector2.one * size;
            image.raycastTarget = false;
            image.sprite = sprite;
            image.color = tint;
            return image;
        }

        ScreenFade Build()
        {
            player = meter.GetComponent<PlayerController>();
            view = Camera.main;
            hint = ImageAt("Direction",IconFactory.Create(IconFactory.Symbol.Arrow),60,normal);
            hint.enabled = false;
            keyA = ImageAt("Key A",IconFactory.Create(IconFactory.Symbol.KeyA),52,safe);
            keyD = ImageAt("Key D",IconFactory.Create(IconFactory.Symbol.KeyD),52,safe);
            keyS = ImageAt("Key S",IconFactory.Create(IconFactory.Symbol.KeyS),52,safe);
            arrowLeft = ImageAt("Arrow Left",hint.sprite,40,normal);
            arrowRight = ImageAt("Arrow Right",hint.sprite,40,normal);
            arrowDown = ImageAt("Arrow Down",hint.sprite,40,normal);
            arrowLeft.rectTransform.localRotation = Quaternion.Euler(0,0,180);
            arrowDown.rectTransform.localRotation = Quaternion.Euler(0,0,-90);
            foreach (var image in new[] {keyA,keyD,keyS,arrowLeft,arrowRight,arrowDown}) image.enabled = false;
            // 고기 던지기(F): 고기가 위로 휘어 뒤쪽으로 날아가는 그림
            dropMeat = ImageAt("Drop Meat",IconFactory.Create(IconFactory.Symbol.MeatToss),64,normal);
            // 던지는 키(F) 키캡 그림
            dropKey = ImageAt("Drop Key",IconFactory.Create(IconFactory.Symbol.KeyF),52,safe);
            dropKey.enabled = false;
            dropMeat.enabled = false;
            toolIcon = ImageAt("Cutters",IconFactory.Create(IconFactory.Symbol.Cutters),55,normal);
            spaceKey = ImageAt("Cut",IconFactory.Create(IconFactory.Symbol.Spacebar),64,safe);
            spaceKey.rectTransform.sizeDelta = new Vector2(118,64);
            toolIcon.enabled = spaceKey.enabled = false;
            // 철조망 절단 게이지: 스페이스 키를 감싸는 원이 연타할수록 찬다.
            var cutRing = IconFactory.Create(IconFactory.Symbol.Ring);
            cutTrack = ImageAt("Cut Track",cutRing,132,new Color(0,0,0,.45f));
            cutFill = ImageAt("Cut Progress",cutRing,132,safe);
            cutFill.type = Image.Type.Filled;
            cutFill.fillMethod = Image.FillMethod.Radial360;
            cutFill.fillOrigin = (int)Image.Origin360.Top;
            cutTrack.enabled = cutFill.enabled = false;
            frost = ImageAt("Frost",IconFactory.Create(IconFactory.Symbol.Frost),0,Color.clear);
            frost.rectTransform.anchorMin = Vector2.zero;
            frost.rectTransform.offsetMin = frost.rectTransform.offsetMax = Vector2.zero;
            meat = ImageAt("Meat",IconFactory.Create(IconFactory.Symbol.Meat),46,normal);
            cover = ImageAt("Sheltered",IconFactory.Create(IconFactory.Symbol.Cover),42,safe);
            // 눈 속 은신 남은 시간: 떠는 얼굴 + 줄어드는 원형 게이지 (숫자 없음)
            var ringSprite = IconFactory.Create(IconFactory.Symbol.Ring);
            coldTrack = ImageAt("Cold Track",ringSprite,78,new Color(0,0,0,.4f));
            coldTimer = ImageAt("Cold Timer",ringSprite,78,safe);
            coldTimer.type = Image.Type.Filled;
            coldTimer.fillMethod = Image.FillMethod.Radial360;
            coldTimer.fillOrigin = (int)Image.Origin360.Top;
            coldTimer.fillClockwise = false;
            coldFace = ImageAt("Cold Face",IconFactory.Create(IconFactory.Symbol.Cold),50,new Color(.82f,.93f,1));
            coldTrack.enabled = coldTimer.enabled = coldFace.enabled = false;
            // 숨 게이지: 머리 위의 폐 아이콘. 남은 숨만큼 아래에서부터 차 있다.
            breath = player.GetComponent<LightEscape.Gimmicks.BreathMeter>();
            if (breath)
            {
                var lungs = IconFactory.Create(IconFactory.Symbol.Lungs);
                lungTrack = ImageAt("Lungs Track",lungs,64,new Color(0,0,0,.5f));
                lungFill = ImageAt("Lungs",lungs,64,safe);
                lungFill.type = Image.Type.Filled;
                lungFill.fillMethod = Image.FillMethod.Vertical;
                lungFill.fillOrigin = (int)Image.OriginVertical.Bottom;
                lungTrack.enabled = lungFill.enabled = false;
            }
            alertIcon = IconFactory.Create(IconFactory.Symbol.Alert);
            suspicionIcon = IconFactory.Create(IconFactory.Symbol.Ring);
            foreach (var dog in FindObjectsByType<PatrolDog>(FindObjectsSortMode.None))
            {
                var outline = ImageAt("Outline",suspicionIcon,56,new Color(0,0,0,.38f));
                var alert = ImageAt("Alert",alertIcon,56,normal);
                var suspicion = ImageAt("Suspicion",suspicionIcon,56,normal);
                suspicion.type = Image.Type.Filled;
                suspicion.fillMethod = Image.FillMethod.Radial360;
                suspicion.fillOrigin = (int)Image.Origin360.Top;
                suspicion.fillAmount = 0;
                indicators.Add((dog,alert,suspicion,outline));
            }
            foreach (var citizen in FindObjectsByType<CitizenWalker>(FindObjectsSortMode.None))
            {
                var outline = ImageAt("Citizen Outline",suspicionIcon,50,new Color(0,0,0,.38f));
                var alert = ImageAt("Citizen Alert",alertIcon,50,normal);
                var fill = ImageAt("Citizen Notice",suspicionIcon,50,normal);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Radial360;
                fill.fillOrigin = (int)Image.Origin360.Top;
                fill.fillAmount = 0;
                citizenMarks.Add((citizen,alert,fill,outline));
            }
            foreach (var police in FindObjectsByType<PoliceSearcher>(FindObjectsSortMode.None))
                policeMarks.Add((police,ImageAt("Police Alert",alertIcon,60,alarmRed)));
            foreach (var guard in FindObjectsByType<LightEscape.Enemies.GuardPatrol>(FindObjectsSortMode.None))
            {
                var g = guard;
                watcherMarks.Add((() => g && g.Suspicious,g.transform,ImageAt("Guard Alert",alertIcon,60,alarmRed)));
            }
            foreach (var handler in FindObjectsByType<LightEscape.Enemies.DogHandler>(FindObjectsSortMode.None))
            {
                var h = handler;
                watcherMarks.Add((() => h && h.Suspicious,h.transform,ImageAt("Handler Alert",alertIcon,60,alarmRed)));
            }
            foreach (var watcher in FindObjectsByType<LightEscape.Enemies.RoofWatcher>(FindObjectsSortMode.None))
            {
                var w = watcher;
                watcherMarks.Add((() => w && w.Suspicious,w.transform,ImageAt("Roof Watcher Alert",alertIcon,60,alarmRed)));
            }
            var squad = FindFirstObjectByType<LightEscape.Enemies.EscapeSquad>();
            if (squad && squad.Guards != null)
                foreach (var member in squad.Guards)
                {
                    var m = member;
                    if (m) watcherMarks.Add((() => m && m.gameObject.activeInHierarchy && LightEscape.Enemies.EscapeSquad.Alarmed,
                        m,ImageAt("Squad Alert",alertIcon,60,alarmRed)));
                }
            // 수색 중 화면 가장자리 비네트 (서리와 같은 가장자리 모양)
            siren = ImageAt("Siren",frost.sprite,0,Color.clear);
            siren.rectTransform.anchorMin = Vector2.zero;
            siren.rectTransform.offsetMin = siren.rectTransform.offsetMax = Vector2.zero;
            eye = IconFactory.Create(false);
            ring = IconFactory.Create(true);
            eyeImage = ImageAt("Eye", eye, 90, safe);
            var track = ImageAt("Track", ring, 144, new Color(0,0,0,.6f));
            gauge = ImageAt("Exposure", ring, 144, normal);
            foreach (var arc in new[] {track, gauge})
            {
                arc.type = Image.Type.Filled;
                arc.fillMethod = Image.FillMethod.Radial180;
                arc.fillOrigin = (int)Image.Origin180.Bottom;
                arc.fillClockwise = true;
                arc.rectTransform.sizeDelta = new Vector2(144,72);
                arc.rectTransform.anchoredPosition += Vector2.up * 36;
            }
            gauge.fillAmount = 0;
            var white = ImageAt("Fade", null, 0, Color.clear);
            white.rectTransform.anchorMin = Vector2.zero;
            white.rectTransform.offsetMin = white.rectTransform.offsetMax = Vector2.zero;
            return white.gameObject.AddComponent<ScreenFade>();
        }

        void LateUpdate()
        {
            if (!meter) { Destroy(gameObject); return; }
            gauge.fillAmount = meter.Value;
            gauge.color = meter.Value >= warningThreshold ? warning : normal;
            eyeImage.color = meter.IsExposed ? warning : safe;
            bool buried = player.State == PlayerState.Buried;
            frost.color = new Color(.8f,.93f,1,buried ? .15f+.85f*player.Frost : 0);
            var above = player.transform.position + Vector3.up *
                (player.State == PlayerState.Normal ? 2.4f : 1.55f);
            if (player.Boat) above.y = player.Boat.transform.position.y + 2.4f;
            // 모퉁이를 돌아도 아이콘이 화면 오른쪽에 붙도록 카메라 기준 오른쪽을 쓴다.
            var side = view ? view.transform.right : Vector3.right;
            // 폐 게이지: 잠수 중, 그리고 수면에서 숨을 다시 채우는 동안 머리 위에 보인다.
            if (breath && lungFill)
            {
                float lungLeft = breath.Value / breath.Cells;
                bool showLungs = player.State == PlayerState.Underwater ||
                    (player.Boat && breath.Value < breath.Cells - .01f);
                var head = player.transform.position + Vector3.up * 2.25f;
                Mark(lungTrack,showLungs,head);
                Mark(lungFill,showLungs,head);
                lungFill.fillAmount = lungLeft;
                // 숨이 얼마 안 남으면 경고색으로 깜빡이고, 잠수 중에는 살짝 들썩인다.
                lungFill.color = lungLeft < .34f
                    ? Color.Lerp(warning,safe,.5f + .5f * Mathf.Sin(Time.time * 12)) : safe;
                float pulse = player.State == PlayerState.Underwater ? 1 + .06f * Mathf.Sin(Time.time * 7) : 1;
                lungFill.rectTransform.localScale = lungTrack.rectTransform.localScale = Vector3.one * pulse;
            }
            Intro(above,side);
            // 첫 보트 / 첫 눈 더미: 숙일 때까지 ↓ 안내
            if (player.State == PlayerState.Underwater) boatTaught = true;
            if (buried) snowTaught = true;
            bool teach = (!boatTaught && player.State == PlayerState.Hang) ||
                (!snowTaught && player.State != PlayerState.Dead && player.Zone<LightEscape.Gimmicks.SnowDrift>());
            if (teach)
            {
                hintUntil = Time.time + .25f;
                jumpHint = false;
                hint.rectTransform.localRotation = Quaternion.FromToRotation(Vector3.right,Vector2.down);
            }
            bool showDrop = player.CanDropMeat && Time.time >= hintUntil;
            Mark(meat, player.Meat && !buried, above + (showDrop ? -side*.48f : Vector3.zero));
            // 화살표가 항상 진행 방향의 반대쪽(뒤)을 가리키도록 좌우를 뒤집는다.
            float facing = Vector3.Dot(player.transform.forward,side) >= 0 ? 1 : -1;
            dropMeat.rectTransform.localScale = new Vector3(facing,1,1) * (1 + .08f * Mathf.Sin(Time.time * 6));
            Mark(dropMeat,showDrop,above + side*.35f + Vector3.up*.1f);
            Mark(dropKey,showDrop,above + side*1.05f + Vector3.up*(.1f + .05f*Mathf.Abs(Mathf.Sin(Time.time*6))));
            if (player.State == PlayerState.Dead) hintUntil = 0;
            bool showJump = jumpHint && Time.time < hintUntil;
            Mark(hint,Time.time < hintUntil,above + side +
                (teach ? Vector3.down * (.08f * Mathf.Abs(Mathf.Sin(Time.time * 6))) : Vector3.zero));
            bool carrying = player.Cutters && !player.Cutters.IsCutting && !player.Cutters.Open;
            bool ready = carrying && player.Cutters.InReach;
            bool cutting = player.Cutters && player.Cutters.IsCutting;
            var cutAt = above + Vector3.up * .25f;
            Mark(cutTrack,cutting,cutAt);
            Mark(cutFill,cutting,cutAt);
            if (cutting)
            {
                cutFill.fillAmount = player.Cutters.Progress;
                Mark(spaceKey,true,cutAt);
                spaceKey.rectTransform.localScale = Vector3.one * (.75f + .1f * Mathf.Abs(Mathf.Sin(Time.time * 14)));
            }
            else if (spaceKey) spaceKey.rectTransform.localScale = Vector3.one;
            Mark(toolIcon,carrying,above + (ready ? -side : Vector3.zero));
            if (!cutting) Mark(spaceKey,ready || showJump,above + side*(showJump ? -.55f : .55f)
                + Vector3.up*(.075f*Mathf.Sin(Time.time*8)));
            Mark(cover,player.State == PlayerState.Hide,above + (player.Meat ? -side*.75f : Vector3.zero));
            // 눈 속: 떠는 얼굴과 남은 은신 시간 링. 얼마 남지 않으면 경고색으로 깜빡이고 더 심하게 떤다.
            float left = buried ? 1 - player.Frost : 0;
            bool low = left < .3f;
            var timerAt = above + Vector3.up * .25f;
            var shake = side * (Mathf.Sin(Time.time * (low ? 55 : 32)) * (low ? .05f : .025f));
            Mark(coldTrack,buried,timerAt);
            Mark(coldTimer,buried,timerAt);
            Mark(coldFace,buried,timerAt + shake);
            if (coldTimer)
            {
                coldTimer.fillAmount = left;
                coldTimer.color = low ? Color.Lerp(warning,safe,.5f + .5f * Mathf.Sin(Time.time * 12)) : safe;
            }
            foreach (var (dog,alert,suspicion,outline) in indicators)
            {
                bool visible = dog && dog.Suspicion > 0;
                var position = dog ? dog.transform.position + Vector3.up * 2.3f : Vector3.zero;
                Mark(alert,visible,position);
                Mark(outline,visible,position);
                Mark(suspicion,visible,position);
                suspicion.fillAmount = Mathf.MoveTowards(suspicion.fillAmount,visible ? dog.Suspicion : 0,Time.deltaTime*4);
            }
            // 시민: 신고 게이지(머리 위 원형 + 느낌표). 가득 차서 전화하는 동안은 경고색으로 깜빡인다.
            foreach (var (citizen,alert,fill,outline) in citizenMarks)
            {
                bool visible = citizen && citizen.Notice > .01f;
                var position = citizen ? citizen.transform.position + Vector3.up * 2.35f : Vector3.zero;
                Mark(alert,visible,position);
                Mark(outline,visible,position);
                Mark(fill,visible,position);
                if (!citizen) continue;
                fill.fillAmount = citizen.Notice;
                var tint = citizen.Reporting ? Color.Lerp(warning,safe,.5f+.5f*Mathf.Sin(Time.time*14)) : normal;
                fill.color = alert.color = tint;
            }
            // 경찰: 출동·수색 중에는 머리 위 느낌표, 화면 가장자리에 빨강/파랑 비네트.
            bool searching = false;
            foreach (var (police,alert) in policeMarks)
            {
                bool alarmed = police && police.Alarmed;
                searching |= alarmed;
                Mark(alert,police && police.Suspicious,police ? police.transform.position + Vector3.up * 2.5f : Vector3.zero);
            }
            foreach (var (active,body,alert) in watcherMarks)
            {
                bool on = body && active();
                Mark(alert,on,on ? body.position + Vector3.up * 2.5f : Vector3.zero);
                if (alert) alert.color = Color.Lerp(alarmRed,Color.white,.25f * Mathf.Max(0,Mathf.Sin(Time.time * 10)));
            }
            // 탈옥 경보: 감옥 사이렌 동안에는 붉은빛만 깜빡인다.
            bool prisonAlarm = LightEscape.Enemies.EscapeSquad.Alarmed;
            searching |= prisonAlarm;
            if (siren)
            {
                sirenLevel = Mathf.MoveTowards(sirenLevel,searching ? 1 : 0,Time.deltaTime * 2);
                bool redPhase = Mathf.Repeat(Time.time,.64f) < .32f;
                var tone = redPhase ? new Color(.88f,.3f,.27f) : new Color(.3f,.45f,.95f);
                if (prisonAlarm) tone = new Color(.88f,.3f,.27f,0) * (redPhase ? 1 : .45f);
                tone.a = sirenLevel * .22f;
                siren.color = tone;
            }
        }

        void Intro(Vector3 above, Vector3 side)
        {
            if (!introStarted) { introStarted = true; introStartX = player.transform.position.x; }
            bool alive = player.State != PlayerState.Dead;
            if (introStep == 0)
            {
                introTimer += Time.deltaTime;
                // 좌우로 조금 걸어 보면 다음 안내(숙이기)로 넘어간다.
                if (introTimer > 1.2f && Mathf.Abs(player.transform.position.x - introStartX) > 2.5f) { introStep = 1; introTimer = 0; }
            }
            else if (introStep == 1)
            {
                introTimer += Time.deltaTime;
                bool crouched = player.State == PlayerState.Crouch || player.State == PlayerState.Hide;
                if ((crouched && introTimer > .6f) || introTimer > 8) introStep = 2;
            }
            float bob = .06f * Mathf.Sin(Time.time * 5);
            var chest = player.transform.position + Vector3.up * 1.1f;
            bool moveKeys = introStep == 0 && alive;
            Mark(keyA,moveKeys,chest - side * 1.35f + Vector3.up * bob);
            Mark(arrowLeft,moveKeys,chest - side * .8f);
            Mark(keyD,moveKeys,chest + side * 1.35f + Vector3.up * bob);
            Mark(arrowRight,moveKeys,chest + side * .8f);
            bool crouchKey = introStep == 1 && alive;
            Mark(keyS,crouchKey,above + Vector3.up * bob);
            Mark(arrowDown,crouchKey,above + side * .55f + Vector3.down * Mathf.Abs(bob));
        }

        void Mark(Image image, bool visible, Vector3 point)
        {
            // Play 중 스크립트가 다시 컴파일되면 새로 추가된 아이콘은 이전 HUD에 없을 수 있다.
            if (!image) return;
            image.enabled = visible && view;
            if (image.enabled) image.rectTransform.position = view.WorldToScreenPoint(point);
        }

        void OnDestroy()
        {
            foreach (var icon in new[] {eye, ring, frost?.sprite, meat?.sprite, cover?.sprite, alertIcon, suspicionIcon, hint?.sprite, toolIcon?.sprite, spaceKey?.sprite, dropMeat?.sprite, dropKey?.sprite, keyA?.sprite, keyD?.sprite, keyS?.sprite, cutFill?.sprite, lungFill?.sprite, coldTimer?.sprite, coldFace?.sprite})
            {
                if (!icon) continue;
                Destroy(icon.texture);
                Destroy(icon);
            }
        }
    }
}
