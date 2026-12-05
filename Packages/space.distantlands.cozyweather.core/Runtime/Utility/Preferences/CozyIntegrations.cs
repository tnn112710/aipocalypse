//  Distant Lands 2026
//  COZY: Stylized Weather 4
//  All code included in this file is protected under the Unity Asset Store Eula

using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace DistantLands.Cozy
{
    public class CozyIntegrations : ScriptableObject
    {
        [SerializeReference]
        public List<CozyIntegration> integrations = new();
        public static List<CozyIntegration> Integrations => Exists ? _instance.integrations : new List<CozyIntegration>();

        public static void Initialize()
        {
            if (Exists) _instance.OnInitialize();
        }

        private void OnInitialize()
        {
            foreach (var integration in integrations)
            {
                if (integration == null) continue;

                integration.Deinitialize();
                integration.Initialize();
            }
        }
        public static void Deinitialize()
        {
            if (_instance != null) _instance.OnDeinitialize();
        }

        private void OnDeinitialize()
        {
            foreach (var integration in integrations)
            {
                if (integration == null) continue;
                integration.Deinitialize();
            }
        }

        //Boilerplate
        public static void ResetInstance()
        {
            Deinitialize();
            _instance = null;
            Initialize();
        }
        private static CozyIntegrations _instance;
        private static bool _warnedMissing;

        /// <summary>
        /// True if a COZY Integrations asset exists in Resources/COZY 4. Logs a single warning if it does not.
        /// </summary>
        public static bool Exists
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<CozyIntegrations>("COZY 4/COZY Integrations");

                    if (_instance == null && !_warnedMissing)
                    {
                        _warnedMissing = true;
                        Debug.LogWarning("COZY: Settings asset 'COZY Integrations' was not found in a Resources/COZY 4 folder, so integrations are disabled. Run Tools > COZY: Weather 4 > Project Setup to create it.");
                    }
                }
                return _instance != null;
            }
        }
        public static CozyIntegrations Instance => Exists ? _instance : null;
        public static bool Setup => _instance != null;

#if UNITY_EDITOR
        public static SerializedObject GetSerializedSettings()
        {
            return Exists ? new SerializedObject(_instance) : null;
        }
#endif
    }
}