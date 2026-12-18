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
        Image hint, dropMeat;
        Image toolIcon, spaceKey;
        float hintUntil;
        bool jumpHint;

        void OnEnable() => GameEvents.OnHint += ShowHint;
        void OnDisable() => GameEvents.OnHint -= ShowHint;

        void ShowHint(Vector2 direction)
        {
            hintUntil = Time.time + 1.5f;
            jumpHint = direction == Vector2.up;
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
            dropMeat = ImageAt("Drop Meat",hint.sprite,48,normal);
            dropMeat.rectTransform.localRotation = Quaternion.Euler(0,0,-90);
            dropMeat.enabled = false;
            toolIcon = ImageAt("Cutters",IconFactory.Create(IconFactory.Symbol.Cutters),55,normal);
            spaceKey = ImageAt("Cut",IconFactory.Create(IconFactory.Symbol.Spacebar),64,safe);
            spaceKey.rectTransform.sizeDelta = new Vector2(118,64);
            toolIcon.enabled = spaceKey.enabled = false;
            frost = ImageAt("Frost",IconFactory.Create(IconFactory.Symbol.Frost),0,Color.clear);
            frost.rectTransform.anchorMin = Vector2.zero;
            frost.rectTransform.offsetMin = frost.rectTransform.offsetMax = Vector2.zero;
            meat = ImageAt("Meat",IconFactory.Create(IconFactory.Symbol.Meat),46,normal);
            cover = ImageAt("Sheltered",IconFactory.Create(IconFactory.Symbol.Cover),42,safe);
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
            bool showDrop = player.CanDropMeat && Time.time >= hintUntil;
            Mark(meat, player.Meat && !buried, above + (showDrop ? Vector3.left*.48f : Vector3.zero));
            Mark(dropMeat,showDrop,above + Vector3.right*.48f + Vector3.up*(.07f*Mathf.Sin(Time.time*6)));
            if (player.State == PlayerState.Dead) hintUntil = 0;
            bool showJump = jumpHint && Time.time < hintUntil;
            Mark(hint,Time.time < hintUntil,above + Vector3.right);
            bool carrying = player.Cutters && !player.Cutters.IsCutting && !player.Cutters.Open;
            bool ready = carrying && player.Cutters.InReach;
            Mark(toolIcon,carrying,above + (ready ? Vector3.left : Vector3.zero));
            Mark(spaceKey,ready || showJump,above + Vector3.right*(showJump ? -.55f : .55f)
                + Vector3.up*(.075f*Mathf.Sin(Time.time*8)));
            Mark(cover,buried || player.State == PlayerState.Hide,above + (!buried && player.Meat ? Vector3.left*.75f : Vector3.zero));
            foreach (var (dog,alert,suspicion,outline) in indicators)
            {
                bool visible = dog && dog.Suspicion > 0;
                var position = dog ? dog.transform.position + Vector3.up * 2.3f : Vector3.zero;
                Mark(alert,visible,position);
                Mark(outline,visible,position);
                Mark(suspicion,visible,position);
                suspicion.fillAmount = Mathf.MoveTowards(suspicion.fillAmount,visible ? dog.Suspicion : 0,Time.deltaTime*4);
            }
        }

        void Mark(Image image, bool visible, Vector3 point)
        {
            image.enabled = visible && view;
            if (image.enabled) image.rectTransform.position = view.WorldToScreenPoint(point);
        }

        void OnDestroy()
        {
            foreach (var icon in new[] {eye, ring, frost?.sprite, meat?.sprite, cover?.sprite, alertIcon, suspicionIcon, hint?.sprite, toolIcon?.sprite, spaceKey?.sprite})
            {
                if (!icon) continue;
                Destroy(icon.texture);
                Destroy(icon);
            }
        }
    }
}
