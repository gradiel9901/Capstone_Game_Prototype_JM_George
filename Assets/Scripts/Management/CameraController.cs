using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

public class CameraController : Singleton<CameraController>
{
    [SerializeField] private float directFollowSmoothTime = 0.08f;

    private CinemachineCamera cinemachineCamera;
#pragma warning disable CS0618
    private CinemachineVirtualCamera cinemachineVirtualCamera;
#pragma warning restore CS0618
    private Vector3 followVelocity;
    private bool useDirectFollow = false;
    private float stuckCheckTimer = 0f;
    private Collider2D activeCameraBounds;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        SetPlayerCameraFollow();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        followVelocity = Vector3.zero;
        SetPlayerCameraFollow();
    }

    private void LateUpdate()
    {
        var player = PlayerController.Instance != null ? PlayerController.Instance : FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        // Re-bind if Cinemachine lost its target or scene changed
        if (!useDirectFollow)
        {
            bool hasRig = false;
            if (cinemachineCamera != null)
            {
                if (cinemachineCamera.Target.TrackingTarget != player.transform)
                    cinemachineCamera.Target.TrackingTarget = player.transform;
                hasRig = true;
            }
#pragma warning disable CS0618
            else if (cinemachineVirtualCamera != null)
            {
                if (cinemachineVirtualCamera.Follow != player.transform)
                    cinemachineVirtualCamera.Follow = player.transform;
                hasRig = true;
            }
#pragma warning restore CS0618

            if (!hasRig)
            {
                SetPlayerCameraFollow();
            }
            else if (Camera.main != null)
            {
                // Safety watchdog: if Cinemachine is ever stuck/clamped away from the player, take over smoothly!
                float dist = Vector2.Distance(Camera.main.transform.position, player.transform.position);
                if (dist > 3.5f)
                {
                    stuckCheckTimer += Time.unscaledDeltaTime;
                    if (stuckCheckTimer > 0.35f)
                    {
                        var brain = FindAnyObjectByType<CinemachineBrain>();
                        if (brain != null) brain.enabled = false;
                        useDirectFollow = true;
                        stuckCheckTimer = 0f;
                    }
                }
                else
                {
                    stuckCheckTimer = 0f;
                }
                if (!useDirectFollow) return;
            }
            else
            {
                return;
            }
        }

        if (useDirectFollow)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 targetPos = new Vector3(player.transform.position.x, player.transform.position.y, cam.transform.position.z);
            if (activeCameraBounds != null && cam.orthographic)
            {
                Bounds b = activeCameraBounds.bounds;
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                if (b.size.x > halfW * 2f)
                    targetPos.x = Mathf.Clamp(targetPos.x, b.min.x + halfW, b.max.x - halfW);
                if (b.size.y > halfH * 2f)
                    targetPos.y = Mathf.Clamp(targetPos.y, b.min.y + halfH, b.max.y - halfH);
            }
            cam.transform.position = Vector3.SmoothDamp(cam.transform.position, targetPos, ref followVelocity, directFollowSmoothTime);
        }
    }

    public void SetPlayerCameraFollow()
    {
        var player = PlayerController.Instance != null ? PlayerController.Instance : FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        useDirectFollow = false;
        cinemachineCamera = null;
#pragma warning disable CS0618
        cinemachineVirtualCamera = null;
#pragma warning restore CS0618

        // Find explicit scene camera boundary if present (e.g. HolyKnights_CameraBoundary)
        activeCameraBounds = null;
        var customBoundGo = GameObject.Find("HolyKnights_CameraBoundary");
        if (customBoundGo != null) activeCameraBounds = customBoundGo.GetComponent<Collider2D>();

        // Ensure CinemachineBrain uses LateUpdate so it matches Interpolated Rigidbody2D
        var brain = FindAnyObjectByType<CinemachineBrain>();
        if (brain != null)
        {
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
        }

        // Try modern Unity 6 CinemachineCamera first
        var foundCm = FindAnyObjectByType<CinemachineCamera>();
        if (foundCm != null && brain != null && brain.enabled)
        {
            bool hasBody = foundCm.GetComponent<CinemachineFollow>() != null
                        || foundCm.GetComponent<CinemachinePositionComposer>() != null;
            if (!hasBody)
            {
                var posComp = foundCm.gameObject.AddComponent<CinemachinePositionComposer>();
                posComp.Damping = new Vector3(0.35f, 0.35f, 0f);
            }

            var confiner = foundCm.GetComponent<CinemachineConfiner2D>();
            if (confiner != null)
            {
                if (activeCameraBounds != null)
                {
                    confiner.BoundingShape2D = activeCameraBounds;
                    confiner.enabled = true;
                    confiner.InvalidateBoundingShapeCache();
                }
                else
                {
                    confiner.enabled = false;
                }
            }

            cinemachineCamera = foundCm;
            cinemachineCamera.Target.TrackingTarget = player.transform;
            return;
        }

        // Fallback for backwards-compatible CinemachineVirtualCamera
#pragma warning disable CS0618
        var foundVcam = FindAnyObjectByType<CinemachineVirtualCamera>();
        if (foundVcam != null && brain != null && brain.enabled)
        {
            var conf2d = foundVcam.GetComponent<CinemachineConfiner2D>();
            if (conf2d != null)
            {
                if (activeCameraBounds != null)
                {
                    conf2d.BoundingShape2D = activeCameraBounds;
                    conf2d.enabled = true;
                    conf2d.InvalidateBoundingShapeCache();
                }
                else
                {
                    conf2d.enabled = false;
                }
            }

            cinemachineVirtualCamera = foundVcam;
            cinemachineVirtualCamera.Follow = player.transform;
            var transposer = cinemachineVirtualCamera.GetCinemachineComponent<CinemachineTransposer>();
            if (transposer != null)
            {
                transposer.m_XDamping = 0.25f;
                transposer.m_YDamping = 0.25f;
            }
            return;
        }
#pragma warning restore CS0618

        // Ultimate fallback: no working Cinemachine rig in this scene -> smooth direct follow on Camera.main!
        if (brain != null) brain.enabled = false;
        useDirectFollow = true;
    }
}
