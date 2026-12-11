using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LoketNusantara.Gameplay
{
    public sealed class KeyboardFocusRing : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        public const float GapThicknessPx = 2f;
        public const float RingThicknessPx = 3f;

        private GameObject _ringContainer;
        private GameObject _innerGapContainer;

        public bool IsFocusRingVisible => _ringContainer != null && _ringContainer.activeSelf;
        public bool HasContrastSeparatorGap => _innerGapContainer != null && IsFocusRingVisible;

        private void Awake()
        {
            EnsureRingVisual();
            _ringContainer.SetActive(false);
        }

        public void OnSelect(BaseEventData eventData)
        {
            EnsureRingVisual();
            _ringContainer.SetActive(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (_ringContainer != null)
            {
                _ringContainer.SetActive(false);
            }
        }

        private void EnsureRingVisual()
        {
            if (_ringContainer != null)
            {
                return;
            }

            Transform existing = transform.Find("FocusRingFrame");
            if (existing != null)
            {
                _ringContainer = existing.gameObject;
                Transform gap = _ringContainer.transform.Find("InnerContrastGap");
                _innerGapContainer = gap != null ? gap.gameObject : _ringContainer;
                return;
            }

            float outerSpan = GapThicknessPx + RingThicknessPx;
            _ringContainer = new GameObject("FocusRingFrame", typeof(RectTransform));
            _ringContainer.transform.SetParent(transform, false);
            var outerRt = _ringContainer.GetComponent<RectTransform>();
            outerRt.anchorMin = Vector2.zero;
            outerRt.anchorMax = Vector2.one;
            outerRt.offsetMin = new Vector2(-outerSpan, -outerSpan);
            outerRt.offsetMax = new Vector2(outerSpan, outerSpan);

            _innerGapContainer = new GameObject("InnerContrastGap", typeof(RectTransform));
            _innerGapContainer.transform.SetParent(_ringContainer.transform, false);
            var gapRt = _innerGapContainer.GetComponent<RectTransform>();
            gapRt.anchorMin = Vector2.zero;
            gapRt.anchorMax = Vector2.one;
            gapRt.offsetMin = new Vector2(RingThicknessPx, RingThicknessPx);
            gapRt.offsetMax = new Vector2(-RingThicknessPx, -RingThicknessPx);

            CreateBorderEdges(_innerGapContainer.transform, GapThicknessPx, LoketTheme.PanelSolidTeak);
            CreateBorderEdges(_ringContainer.transform, RingThicknessPx, LoketTheme.AccentAgedBrass);
        }

        private static void CreateBorderEdges(Transform parent, float px, Color color)
        {
            CreateEdgeBar("Top", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -px), Vector2.zero, color);
            CreateEdgeBar("Bottom", parent, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, px), color);
            CreateEdgeBar("Left", parent, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(px, 0f), color);
            CreateEdgeBar("Right", parent, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-px, 0f), Vector2.zero, color);
        }

        private static void CreateEdgeBar(
            string barName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            var go = new GameObject(barName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }
    }
}
