using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SC_Vefects_Demo_Manager : MonoBehaviour
{
    public ParticleSystem[] VFXList;
    public Transform spawnOffSet;

    [SerializeField] private float loopTime = 6f;

    private int currentVFXIndex;
    private GameObject spawnedVFX;
    private float currentTime;

    private void Update()
    {
        currentTime -= Time.deltaTime;

        if (currentTime <= 0f)
        {
            SpawnVFX();
        }

        HandleInput();
    }

    private void HandleInput()
    {
        if (VFXList == null || VFXList.Length == 0)
        {
            return;
        }

        bool nextPressed = false;
        bool previousPressed = false;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            nextPressed = Keyboard.current.rightArrowKey.wasPressedThisFrame;
            previousPressed = Keyboard.current.leftArrowKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        nextPressed = Input.GetKeyDown(KeyCode.RightArrow);
        previousPressed = Input.GetKeyDown(KeyCode.LeftArrow);
#endif

        if (nextPressed)
        {
            currentVFXIndex = (currentVFXIndex + 1) % VFXList.Length;
            SpawnVFX();
        }
        else if (previousPressed)
        {
            currentVFXIndex = (currentVFXIndex - 1 + VFXList.Length) % VFXList.Length;
            SpawnVFX();
        }
    }

    private void SpawnVFX()
    {
        if (VFXList == null || VFXList.Length == 0 || VFXList[currentVFXIndex] == null)
        {
            currentTime = loopTime;
            return;
        }

        Transform spawnPoint = spawnOffSet != null ? spawnOffSet : transform;

        if (spawnedVFX != null)
        {
            Destroy(spawnedVFX);
        }

        spawnedVFX = Instantiate(
            VFXList[currentVFXIndex].gameObject,
            spawnPoint.position,
            spawnPoint.rotation);

        currentTime = loopTime;
    }
}
