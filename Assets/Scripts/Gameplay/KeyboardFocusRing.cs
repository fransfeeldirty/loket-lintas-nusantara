using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LoketNusantara.Gameplay
{
    public sealed class KeyboardFocusRing : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        public const float RingThicknessPx = 3f;
        private GameObject _ringContainer;

        public bool IsFocusRingVisible => _ringContainer != null && _ringContainer.activeSelf;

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
                return;
            }

            _ringContainer = new GameObject("FocusRingFrame", typeof(RectTransform));
            _ringContainer.transform.SetParent(transform, false);
            var rt = _ringContainer.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-RingThicknessPx, -RingThicknessPx);
            rt.offsetMax = new Vector2(RingThicknessPx, RingThicknessPx);

            CreateEdgeBar("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -RingThicknessPx), Vector2.zero);
            CreateEdgeBar("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, RingThicknessPx));
            CreateEdgeBar("Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(RingThicknessPx, 0f));
            CreateEdgeBar("Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-RingThicknessPx, 0f), Vector2.zero);
        }

        private void CreateEdgeBar(string barName, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(barName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_ringContainer.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.GetComponent<Image>();
            img.color = LoketTheme.AccentAgedBrass;
            img.raycastTarget = false;
        }
    }
}
