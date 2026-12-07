using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameMuseum.Person1.Integration
{
    /// <summary>
    /// Interface that Person 3's Vuforia AR controller can implement (or attach via scene/prefab)
    /// to plug cleanly into Person 1's museum flow.
    /// </summary>
    public interface IPerson3ARModule
    {
        void ActivateAR(string targetId);
        void DeactivateAR();
        bool IsTargetTracked { get; }
        string ActiveTargetId { get; }
    }

    /// <summary>
    /// Host bridge owned by Person 1 that mounts or loads Person 3's AR scene/prefab
    /// without coupling Person 1 to Vuforia SDK types directly.
    /// </summary>
    public class ARModuleBridge : MonoBehaviour
    {
        [Header("Person 3 AR Integration Slots")]
        [Tooltip("Optional scene name (added to Build Settings) created by Person 3 for Vuforia AR.")]
        [SerializeField] private string arSceneName = "";
        [Tooltip("Optional AR prefab or scene object provided by Person 3.")]
        [SerializeField] private GameObject arModulePrefab;
        [SerializeField] private Transform arMountRoot;

        private GameObject _instantiatedArObject;
        private IPerson3ARModule _linkedModule;
        private bool _arSceneLoaded;

        public bool HasLinkedModule => _linkedModule != null || !string.IsNullOrEmpty(arSceneName) || arModulePrefab != null;
        public string CurrentTargetId { get; private set; }
        public string StatusMessage { get; private set; } = "Ready (Awaiting Person 3 AR Module)";

        public event Action<string> OnStatusChanged;

        public void ActivateForTarget(string targetId)
        {
            CurrentTargetId = targetId;

            if (_linkedModule == null && arModulePrefab != null && _instantiatedArObject == null)
            {
                _instantiatedArObject = Instantiate(arModulePrefab, arMountRoot != null ? arMountRoot : transform);
                _linkedModule = _instantiatedArObject.GetComponentInChildren<IPerson3ARModule>(true);
            }

            if (_instantiatedArObject != null)
                _instantiatedArObject.SetActive(true);

            if (_linkedModule != null)
            {
                _linkedModule.ActivateAR(targetId);
                SetStatus($"Person 3 AR active for target '{targetId}'");
                return;
            }

            if (!string.IsNullOrEmpty(arSceneName))
            {
                TryLoadArSceneAdditive();
                return;
            }

            SetStatus($"AR Host ready for '{targetId}'. Assign Person 3's AR Prefab or Scene Name in ARModuleBridge.");
        }

        public void Deactivate()
        {
            _linkedModule?.DeactivateAR();
            if (_instantiatedArObject != null)
                _instantiatedArObject.SetActive(false);

            if (_arSceneLoaded && !string.IsNullOrEmpty(arSceneName))
            {
                Scene loaded = SceneManager.GetSceneByName(arSceneName);
                if (loaded.IsValid() && loaded.isLoaded)
                    SceneManager.UnloadSceneAsync(loaded);
                _arSceneLoaded = false;
            }
        }

        public void TryLoadArSceneAdditive()
        {
            if (string.IsNullOrEmpty(arSceneName))
            {
                SetStatus("No Person 3 AR scene name configured yet.");
                return;
            }

            if (_arSceneLoaded)
            {
                SetStatus($"AR scene '{arSceneName}' already loaded.");
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(arSceneName))
            {
                SetStatus($"AR scene '{arSceneName}' is not in Build Settings yet.");
                return;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(arSceneName, LoadSceneMode.Additive);
            if (op != null)
            {
                op.completed += _ =>
                {
                    _arSceneLoaded = true;
                    SetStatus($"Loaded Person 3 AR scene '{arSceneName}'.");
                };
            }
        }

        public void SimulateTargetDetected(string targetId)
        {
            CurrentTargetId = targetId;
            SetStatus($"Simulated Vuforia target '{targetId}' tracked (waiting for Person 3 3D prefab).");
        }

        private void SetStatus(string msg)
        {
            StatusMessage = msg;
            OnStatusChanged?.Invoke(msg);
        }
    }
}
