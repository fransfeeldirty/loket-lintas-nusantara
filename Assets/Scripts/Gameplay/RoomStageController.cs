using LoketNusantara.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LoketNusantara.Gameplay
{
    public enum LampIndicatorState
    {
        Neutral,
        PassGreen,
        FailRed
    }

    public sealed class RoomStageController : MonoBehaviour
    {
        private Transform _doorLoket;
        private Renderer _panoramaRenderer;
        private Renderer _deskBulbRenderer;
        private Renderer _doorBulbRenderer;
        private Transform _deskNameplate;
        private Transform _propSpawnPoint;
        private Transform _npcChair;

        private Light _deskPointLight;
        private Light _doorPointLight;
        private AudioSource _stingSource;
        private Text _nameplateUiText;

        private Material _runtimePanoramaMat;
        private Material _runtimeDeskBulbMat;
        private Material _runtimeDoorBulbMat;

        private float _targetDoorYaw;

        public Texture2D CurrentPanoramaTexture { get; private set; }
        public LampIndicatorState CurrentLampState { get; private set; } = LampIndicatorState.Neutral;
        public bool IsDoorOpen { get; private set; }
        public string NameplateText => _nameplateUiText != null ? _nameplateUiText.text : string.Empty;
        public Transform DoorSpawnTransform => _doorLoket;
        public Transform NpcChairTransform => _npcChair;

        private void Awake()
        {
            if (_npcChair == null)
            {
                BindRoomHierarchy(transform);
            }
        }

        public void BindRoomHierarchy(Transform roomRoot)
        {
            if (roomRoot == null)
            {
                return;
            }

            _doorLoket = roomRoot.Find("Door_Loket");
            Transform panoTf = roomRoot.Find("Panorama_Screen");
            Transform deskBulbTf = roomRoot.Find("Lamp_Desk_Bulb");
            Transform doorBulbTf = roomRoot.Find("Lamp_Door_Bulb");
            _deskNameplate = roomRoot.Find("Desk_Nameplate");
            _propSpawnPoint = roomRoot.Find("Prop_SpawnPoint");
            _npcChair = roomRoot.Find("NPC_Chair");

            _panoramaRenderer = panoTf != null ? panoTf.GetComponent<Renderer>() : null;
            _deskBulbRenderer = deskBulbTf != null ? deskBulbTf.GetComponent<Renderer>() : null;
            _doorBulbRenderer = doorBulbTf != null ? doorBulbTf.GetComponent<Renderer>() : null;

            if (_panoramaRenderer != null && _panoramaRenderer.sharedMaterial != null)
            {
                _runtimePanoramaMat = new Material(_panoramaRenderer.sharedMaterial);
                _panoramaRenderer.sharedMaterial = _runtimePanoramaMat;
            }
            if (_deskBulbRenderer != null && _deskBulbRenderer.sharedMaterial != null)
            {
                _runtimeDeskBulbMat = new Material(_deskBulbRenderer.sharedMaterial);
                _deskBulbRenderer.sharedMaterial = _runtimeDeskBulbMat;
                _deskPointLight = EnsureIndicatorLight(deskBulbTf, range: 2.6f, intensity: 1.4f);
            }
            if (_doorBulbRenderer != null && _doorBulbRenderer.sharedMaterial != null)
            {
                _runtimeDoorBulbMat = new Material(_doorBulbRenderer.sharedMaterial);
                _doorBulbRenderer.sharedMaterial = _runtimeDoorBulbMat;
                _doorPointLight = EnsureIndicatorLight(doorBulbTf, range: 3.0f, intensity: 1.2f);
            }

            if (_deskNameplate != null)
            {
                _nameplateUiText = EnsureNameplateText(_deskNameplate);
            }

            _stingSource = gameObject.GetComponent<AudioSource>();
            if (_stingSource == null)
            {
                _stingSource = gameObject.AddComponent<AudioSource>();
                _stingSource.playOnAwake = false;
                _stingSource.spatialBlend = 0f;
                _stingSource.volume = 0.65f;
            }

            SetLampState(LampIndicatorState.Neutral);
            SetDoorOpen(false);
        }

        public void ApplyTribeTheme(TribeProfile tribe)
        {
            if (tribe == null)
            {
                return;
            }

            CurrentPanoramaTexture = tribe.panoramaTexture;
            if (_runtimePanoramaMat != null)
            {
                _runtimePanoramaMat.mainTexture = tribe.panoramaTexture;
                _runtimePanoramaMat.color = Color.white;
            }

            if (_propSpawnPoint != null)
            {
                for (int i = _propSpawnPoint.childCount - 1; i >= 0; i--)
                {
                    Transform child = _propSpawnPoint.GetChild(i);
                    if (Application.isPlaying)
                    {
                        Destroy(child.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(child.gameObject);
                    }
                }

                if (tribe.deskPropPrefab != null)
                {
                    GameObject prop = Instantiate(tribe.deskPropPrefab, _propSpawnPoint);
                    prop.name = tribe.deskPropPrefab.name;
                    prop.transform.localPosition = Vector3.zero;
                    prop.transform.localRotation = Quaternion.identity;
                }
            }

            if (_nameplateUiText != null)
            {
                _nameplateUiText.text = $"{tribe.npcDisplayName}\n{tribe.regionName}";
            }

            if (Application.isPlaying && _stingSource != null && tribe.entranceStingClip != null)
            {
                _stingSource.PlayOneShot(tribe.entranceStingClip, 0.7f);
            }
        }

        public void SetLampState(LampIndicatorState state)
        {
            CurrentLampState = state;
            Color albedo;
            Color emission;
            Color lightColor;
            float lightIntensity;

            switch (state)
            {
                case LampIndicatorState.PassGreen:
                    albedo = new Color(0.22f, 0.95f, 0.45f);
                    emission = new Color(0.15f, 1.45f, 0.42f);
                    lightColor = new Color(0.25f, 0.96f, 0.48f);
                    lightIntensity = 2.4f;
                    break;
                case LampIndicatorState.FailRed:
                    albedo = new Color(0.96f, 0.22f, 0.22f);
                    emission = new Color(1.55f, 0.14f, 0.14f);
                    lightColor = new Color(0.98f, 0.24f, 0.24f);
                    lightIntensity = 2.5f;
                    break;
                default:
                    albedo = new Color(0.98f, 0.93f, 0.80f);
                    emission = new Color(0.55f, 0.48f, 0.34f);
                    lightColor = new Color(1.0f, 0.92f, 0.78f);
                    lightIntensity = 1.1f;
                    break;
            }

            ApplyBulbColors(_runtimeDeskBulbMat, _deskPointLight, albedo, emission, lightColor, lightIntensity);
            ApplyBulbColors(_runtimeDoorBulbMat, _doorPointLight, albedo, emission, lightColor, lightIntensity * 0.9f);
        }

        public void SetDoorOpen(bool isOpen)
        {
            IsDoorOpen = isOpen;
            _targetDoorYaw = isOpen ? -85f : 0f;
            if (!Application.isPlaying && _doorLoket != null)
            {
                _doorLoket.localRotation = Quaternion.Euler(0f, _targetDoorYaw, 0f);
            }
        }

        private void Update()
        {
            if (_doorLoket != null)
            {
                Quaternion targetRot = Quaternion.Euler(0f, _targetDoorYaw, 0f);
                _doorLoket.localRotation = Quaternion.Slerp(_doorLoket.localRotation, targetRot, Time.deltaTime * 6.5f);
            }
        }

        private static void ApplyBulbColors(
            Material mat,
            Light pointLight,
            Color albedo,
            Color emission,
            Color lightColor,
            float intensity)
        {
            if (mat != null)
            {
                mat.color = albedo;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            if (pointLight != null)
            {
                pointLight.color = lightColor;
                pointLight.intensity = intensity;
            }
        }

        private static Light EnsureIndicatorLight(Transform bulbTransform, float range, float intensity)
        {
            if (bulbTransform == null)
            {
                return null;
            }

            Transform existing = bulbTransform.Find("IndicatorPointLight");
            if (existing != null && existing.GetComponent<Light>() != null)
            {
                return existing.GetComponent<Light>();
            }

            var lightGo = new GameObject("IndicatorPointLight");
            lightGo.transform.SetParent(bulbTransform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.05f, 0.08f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        private static Text EnsureNameplateText(Transform nameplate)
        {
            Transform existing = nameplate.Find("NameplateCanvas");
            if (existing != null)
            {
                var found = existing.GetComponentInChildren<Text>();
                if (found != null)
                {
                    return found;
                }
            }

            var canvasGo = new GameObject("NameplateCanvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(nameplate, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0.055f, -0.025f);
            canvasGo.transform.localRotation = Quaternion.Euler(18f, 180f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.001f;

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 95f);

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            var txt = textGo.GetComponent<Text>();
            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtinFont == null)
            {
                builtinFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 24);
            }
            txt.font = builtinFont;
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.96f, 0.88f, 0.62f);
            return txt;
        }
    }
}
