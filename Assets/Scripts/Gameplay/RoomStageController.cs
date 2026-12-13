using System.Collections;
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
        private Renderer _doorRenderer;
        private Renderer _panoramaRenderer;
        private Renderer _deskBulbRenderer;
        private Renderer _doorBulbRenderer;
        private Renderer _serviceDeskRenderer;
        private Renderer _npcChairRenderer;
        private Renderer _floorRenderer;
        private Transform _deskNameplate;
        private Renderer _nameplateRenderer;
        private Transform _propSpawnPoint;
        private Transform _npcChair;

        private Light _deskPointLight;
        private Light _doorPointLight;
        private AudioSource _stingSource;
        private AudioClip _stampPassClip;
        private AudioClip _bellPassClip;
        private AudioClip _failBuzzClip;
        private Text _nameplateUiText;
        private Transform _nameplateCanvasTf;

        private Material _runtimePanoramaMat;
        private Material _runtimeDeskBulbMat;
        private Material _runtimeDoorBulbMat;

        private Quaternion _doorClosedLocalRotation = Quaternion.identity;
        private Vector3 _doorLocalHingeAxis = Vector3.up;
        private float _currentDoorAngle;
        private float _targetDoorAngle;

        public Texture2D CurrentPanoramaTexture { get; private set; }
        public LampIndicatorState CurrentLampState { get; private set; } = LampIndicatorState.Neutral;
        public bool IsDoorOpen { get; private set; }
        public string NameplateText => _nameplateUiText != null ? _nameplateUiText.text : string.Empty;
        public Transform DoorSpawnTransform => _doorLoket;
        public Transform NpcChairTransform => _npcChair;
        public Transform NameplateCanvasTransform => _nameplateCanvasTf;

        public Vector3 DeskWorldCenter => _serviceDeskRenderer != null
            ? _serviceDeskRenderer.bounds.center
            : transform.position + new Vector3(0f, 0.39f, 0.2f);

        public float FloorTopWorldY => _floorRenderer != null
            ? _floorRenderer.bounds.max.y
            : transform.position.y;

        public Vector3 SeatedNpcWorldPosition
        {
            get
            {
                Vector3 chairCenter = _npcChairRenderer != null
                    ? _npcChairRenderer.bounds.center
                    : (_npcChair != null ? _npcChair.position : transform.position + new Vector3(0f, 0f, 0.95f));
                return new Vector3(chairCenter.x, FloorTopWorldY, chairCenter.z);
            }
        }

        public Vector3 DoorwayEntryWorldPosition
        {
            get
            {
                Vector3 doorCenter = _doorRenderer != null
                    ? _doorRenderer.bounds.center
                    : (_doorLoket != null ? _doorLoket.position : transform.position + new Vector3(-0.9f, 0f, 2.45f));
                return new Vector3(doorCenter.x, FloorTopWorldY, doorCenter.z);
            }
        }

        public Vector3 PlayerSideForwardDirection
        {
            get
            {
                Vector3 chairToDesk = DeskWorldCenter - SeatedNpcWorldPosition;
                chairToDesk.y = 0f;
                return chairToDesk.sqrMagnitude > 0.0001f ? chairToDesk.normalized : Vector3.back;
            }
        }

        private void Awake()
        {
            if (_npcChair == null || _serviceDeskRenderer == null)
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
            _doorRenderer = _doorLoket != null ? _doorLoket.GetComponent<Renderer>() : null;
            Transform panoTf = roomRoot.Find("Panorama_Screen");
            Transform deskBulbTf = roomRoot.Find("Lamp_Desk_Bulb");
            Transform doorBulbTf = roomRoot.Find("Lamp_Door_Bulb");
            Transform deskTf = roomRoot.Find("Service_Desk");
            Transform floorTf = roomRoot.Find("Room_Floor");
            _deskNameplate = roomRoot.Find("Desk_Nameplate");
            _propSpawnPoint = roomRoot.Find("Prop_SpawnPoint");
            _npcChair = roomRoot.Find("NPC_Chair");

            _panoramaRenderer = panoTf != null ? panoTf.GetComponent<Renderer>() : null;
            _deskBulbRenderer = deskBulbTf != null ? deskBulbTf.GetComponent<Renderer>() : null;
            _doorBulbRenderer = doorBulbTf != null ? doorBulbTf.GetComponent<Renderer>() : null;
            _serviceDeskRenderer = deskTf != null ? deskTf.GetComponent<Renderer>() : null;
            _npcChairRenderer = _npcChair != null ? _npcChair.GetComponent<Renderer>() : null;
            _floorRenderer = floorTf != null ? floorTf.GetComponent<Renderer>() : null;
            _nameplateRenderer = _deskNameplate != null ? _deskNameplate.GetComponent<Renderer>() : null;

            if (_doorLoket != null)
            {
                _doorClosedLocalRotation = _doorLoket.localRotation;
                Vector3 parentLocalUp = _doorLoket.parent != null
                    ? _doorLoket.parent.InverseTransformDirection(Vector3.up)
                    : Vector3.up;
                _doorLocalHingeAxis = (Quaternion.Inverse(_doorClosedLocalRotation) * parentLocalUp).normalized;
            }

            if (_panoramaRenderer != null && _panoramaRenderer.sharedMaterial != null)
            {
                _runtimePanoramaMat = new Material(_panoramaRenderer.sharedMaterial);
                _panoramaRenderer.sharedMaterial = _runtimePanoramaMat;
            }
            if (_deskBulbRenderer != null && _deskBulbRenderer.sharedMaterial != null)
            {
                _runtimeDeskBulbMat = new Material(_deskBulbRenderer.sharedMaterial);
                _deskBulbRenderer.sharedMaterial = _runtimeDeskBulbMat;
                _deskPointLight = EnsureIndicatorLight(deskBulbTf, _deskBulbRenderer, range: 2.6f, intensity: 1.4f);
            }
            if (_doorBulbRenderer != null && _doorBulbRenderer.sharedMaterial != null)
            {
                _runtimeDoorBulbMat = new Material(_doorBulbRenderer.sharedMaterial);
                _doorBulbRenderer.sharedMaterial = _runtimeDoorBulbMat;
                _doorPointLight = EnsureIndicatorLight(doorBulbTf, _doorBulbRenderer, range: 3.0f, intensity: 1.2f);
            }

            if (_deskNameplate != null)
            {
                _nameplateUiText = EnsureNameplateText(_deskNameplate, _nameplateRenderer, out _nameplateCanvasTf);
            }

            _stingSource = gameObject.GetComponent<AudioSource>();
            if (_stingSource == null)
            {
                _stingSource = gameObject.AddComponent<AudioSource>();
                _stingSource.playOnAwake = false;
                _stingSource.spatialBlend = 0f;
                _stingSource.volume = 0.65f;
            }

            _stampPassClip = Resources.Load<AudioClip>("SFX/Sfx_StampPass");
            _bellPassClip = Resources.Load<AudioClip>("SFX/Sfx_BellPass");
            _failBuzzClip = Resources.Load<AudioClip>("SFX/Sfx_FailBuzz");

            SetLampState(LampIndicatorState.Neutral);
            SetDoorOpen(false);
        }

        public void PlayPassPayoffSfx()
        {
            if (!Application.isPlaying || _stingSource == null)
            {
                return;
            }
            if (_stampPassClip != null)
            {
                _stingSource.PlayOneShot(_stampPassClip, 0.75f);
            }
            if (_bellPassClip != null)
            {
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(PlayBellAfterDelayRoutine(0.14f));
                }
                else
                {
                    _stingSource.PlayOneShot(_bellPassClip, 0.70f);
                }
            }
        }

        private IEnumerator PlayBellAfterDelayRoutine(float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);
            if (_stingSource != null && _bellPassClip != null)
            {
                _stingSource.PlayOneShot(_bellPassClip, 0.70f);
            }
        }

        public void PlayFailBuzzSfx()
        {
            if (!Application.isPlaying || _stingSource == null || _failBuzzClip == null)
            {
                return;
            }
            _stingSource.PlayOneShot(_failBuzzClip, 0.65f);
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
                    prop.transform.position = _propSpawnPoint.position;
                    prop.transform.rotation = Quaternion.LookRotation(-PlayerSideForwardDirection, Vector3.up);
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
            _targetDoorAngle = isOpen ? -85f : 0f;
            if (!Application.isPlaying && _doorLoket != null)
            {
                _currentDoorAngle = _targetDoorAngle;
                _doorLoket.localRotation = _doorClosedLocalRotation * Quaternion.AngleAxis(_currentDoorAngle, _doorLocalHingeAxis);
            }
        }

        private void Update()
        {
            if (_doorLoket != null)
            {
                _currentDoorAngle = Mathf.Lerp(_currentDoorAngle, _targetDoorAngle, Time.deltaTime * 6.5f);
                _doorLoket.localRotation = _doorClosedLocalRotation * Quaternion.AngleAxis(_currentDoorAngle, _doorLocalHingeAxis);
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

        private Light EnsureIndicatorLight(Transform bulbTransform, Renderer bulbRenderer, float range, float intensity)
        {
            if (bulbTransform == null)
            {
                return null;
            }

            Vector3 bulbWorldCenter = bulbRenderer != null ? bulbRenderer.bounds.center : bulbTransform.position;
            Vector3 towardRoomInterior = (DeskWorldCenter + Vector3.up * 0.5f - bulbWorldCenter);
            Vector3 lightWorldPos = bulbWorldCenter + (towardRoomInterior.sqrMagnitude > 0.001f
                ? towardRoomInterior.normalized * 0.12f
                : Vector3.zero);

            Transform existing = bulbTransform.Find("IndicatorPointLight");
            if (existing != null && existing.GetComponent<Light>() != null)
            {
                existing.position = lightWorldPos;
                return existing.GetComponent<Light>();
            }

            var lightGo = new GameObject("IndicatorPointLight");
            lightGo.transform.SetParent(bulbTransform, true);
            lightGo.transform.position = lightWorldPos;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            return light;
        }

        private Text EnsureNameplateText(Transform nameplate, Renderer nameplateRenderer, out Transform canvasTf)
        {
            Vector3 plateCenter = nameplateRenderer != null ? nameplateRenderer.bounds.center : nameplate.position;
            Vector3 toPlayer = PlayerSideForwardDirection;
            float depthOffset = nameplateRenderer != null ? Mathf.Max(nameplateRenderer.bounds.extents.x, nameplateRenderer.bounds.extents.z) * 0.45f + 0.015f : 0.03f;
            Vector3 worldCanvasPos = plateCenter + toPlayer * depthOffset + Vector3.up * 0.005f;
            Quaternion worldCanvasRot = Quaternion.LookRotation(-toPlayer, Vector3.up) * Quaternion.Euler(-16f, 0f, 0f);

            Transform existing = nameplate.Find("NameplateCanvas");
            if (existing != null)
            {
                existing.position = worldCanvasPos;
                existing.rotation = worldCanvasRot;
                canvasTf = existing;
                var found = existing.GetComponentInChildren<Text>();
                if (found != null)
                {
                    return found;
                }
            }

            var canvasGo = new GameObject("NameplateCanvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(nameplate, true);
            canvasGo.transform.position = worldCanvasPos;
            canvasGo.transform.rotation = worldCanvasRot;
            canvasGo.transform.localScale = Vector3.one * 0.001f;
            canvasTf = canvasGo.transform;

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
            txt.font = LoketTheme.GetUiFont();
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = LoketTheme.AccentAgedBrass;
            return txt;
        }
    }
}
