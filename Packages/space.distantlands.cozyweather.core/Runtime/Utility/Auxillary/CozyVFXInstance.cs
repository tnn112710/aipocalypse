//  Distant Lands 2026
//  COZY: Stylized Weather 4
//  All code included in this file is protected under the Unity Asset Store Eula

using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

namespace DistantLands.Cozy
{
    [AddComponentMenu("Distant Lands/Cozy/Visual Effect Manager")]
    [ExecuteAlways]
    [RequireComponent(typeof(VisualEffect))]
    public class CozyVFXInstance : MonoBehaviour
    {
        private bool playingAtMaxIntensity = false;
        private bool stopped = false;
        private bool useIntensity = true;
        private bool useWind = true;
        private bool useWorldOffset = true;
        private VisualEffect visualEffect;

        private static readonly int renderDistanceID = Shader.PropertyToID("RenderDistance");
        private static readonly int windDirectionID = Shader.PropertyToID("Wind");
        private static readonly int worldOffsetID = Shader.PropertyToID("WorldOffset");
        private static readonly int intensityID = Shader.PropertyToID("Intensity");

        CozyWindModule wind;

        void OnEnable()
        {
            Initialize();
        }

        public void Initialize()
        {
            playingAtMaxIntensity = false;
            stopped = false;
            useIntensity = true;

            visualEffect = GetComponent<VisualEffect>();

            if (visualEffect.HasFloat(renderDistanceID))
                visualEffect.SetFloat(renderDistanceID, CozyPreferences.FXRenderDistance);

            useWind = CozyWeather.Instance && CozyWeather.Instance.GetModule(out wind) && visualEffect.HasVector3(windDirectionID);
            useWorldOffset = CozyWeather.Instance && visualEffect.HasVector3(worldOffsetID);

            if (useWorldOffset)
                CozyWeather.OnWorldShift += ShiftWorld;

            if (!visualEffect.HasFloat(intensityID))
            {
                Debug.LogWarning("COZY VFX need to have a property called 'Intensity' in order to be manipulable. This system will only toggle rather than adjust intensity.");
                useIntensity = false;
            }
        }

        void OnDisable()
        {
            if (useWorldOffset)
                CozyWeather.OnWorldShift -= ShiftWorld;
        }

        void ShiftWorld(Vector3 offset)
        {
            StartCoroutine(UpdateWorldOffset(offset));
        }

        IEnumerator UpdateWorldOffset(Vector3 offset)
        {
            if (!useWorldOffset) yield break;

            visualEffect.SetVector3(worldOffsetID, offset);
            yield return null;
            visualEffect.SetVector3(worldOffsetID, Vector3.zero);

        }

        public void Play(float strength, float targetWeight)
        {
            if (playingAtMaxIntensity && strength == 1) return;
            if (stopped && strength == 0) return;

            if (stopped) visualEffect.Play();

            if (useIntensity)
                visualEffect.SetFloat(intensityID, strength * targetWeight);

            if (useWind)
                visualEffect.SetVector3(windDirectionID, wind.WindDirection * wind.WindStrength);

            playingAtMaxIntensity = strength == 1;
            stopped = strength == 0;

            if (stopped)
                visualEffect.Stop();
        }

    }
}