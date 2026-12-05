using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
public class CameraController : MonoBehaviour
{
    [Header("Target Follow (Sedikit Pergerakan Kamera)")]
    public Transform target;
    [Range(0f, 1f)]
    public float followStrength = 0.25f; // Kamera bergerak sedikit (25%) mengikuti arah pemain dari tengah area
    public float maxOffsetX = 1.5f;      // Batas geser kamera X agar tetap di dalam tile Ground
    public float maxOffsetY = 1.2f;      // Batas geser kamera Y agar tetap di dalam tile Ground
    public float smoothTime = 0.18f;

    [Header("Ukuran Area & Invisible Wall (18 x 10 Tile)")]
    public Vector2 areaCenter = Vector2.zero;
    public Vector2 wallsOffset = new Vector2(0f, -1f);
    public Vector2 areaSize = new Vector2(18f, 10f); // 18 tile x 10 tile
    public float wallThickness = 1f;

    [Header("Pengaturan Vignette")]
    [Range(0f, 1f)]
    public float vignetteIntensity = 0.42f;
    [Range(0f, 1f)]
    public float vignetteSmoothness = 0.45f;

    private Vector3 currentVelocity;

    private void OnEnable()
    {
        SetupPostProcessingAndVignette();
        SetupInvisibleWalls();
    }

    private void Start()
    {
        FindPlayerTarget();
        SetupPostProcessingAndVignette();
        SetupInvisibleWalls();
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;

        if (target == null)
        {
            FindPlayerTarget();
            if (target == null) return;
        }

        // Hitung sedikit pergeseran kamera mengikuti posisi pemain dari pusat area (18x10)
        Vector2 playerOffset = (Vector2)target.position - areaCenter;
        float offsetX = Mathf.Clamp(playerOffset.x * followStrength, -maxOffsetX, maxOffsetX);
        float offsetY = Mathf.Clamp(playerOffset.y * followStrength, -maxOffsetY, maxOffsetY);

        Vector3 desiredPosition = new Vector3(
            areaCenter.x + offsetX,
            areaCenter.y + offsetY,
            transform.position.z
        );

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
    }

    private void FindPlayerTarget()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            target = playerObj.transform;
        }
    }

    public void SetupPostProcessingAndVignette()
    {
        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            // Pastikan ukuran kamera tetap 10 tile tinggi (orthographicSize = 5 -> 18x10 tile pada 16:9)
            cam.orthographicSize = areaSize.y * 0.5f;

            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
            }
        }

        Volume volume = GetComponent<Volume>();
        if (volume == null)
        {
            volume = FindFirstObjectByType<Volume>();
        }
        if (volume == null)
        {
            volume = gameObject.AddComponent<Volume>();
        }

        volume.isGlobal = true;
        if (volume.sharedProfile == null)
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Vignette vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(vignetteIntensity);
            vig.smoothness.Override(vignetteSmoothness);
            volume.sharedProfile = profile;
        }
        else if (volume.sharedProfile.TryGet(out Vignette existingVignette))
        {
            existingVignette.active = true;
            existingVignette.intensity.Override(vignetteIntensity);
            existingVignette.smoothness.Override(vignetteSmoothness);
        }
        else
        {
            Vignette vig = volume.sharedProfile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(vignetteIntensity);
            vig.smoothness.Override(vignetteSmoothness);
        }
    }

    [ContextMenu("Setup 18x10 Invisible Walls")]
    public void SetupInvisibleWalls()
    {
        GameObject wallsRoot = GameObject.Find("InvisibleWalls_18x10");
        bool createdNew = false;
        if (wallsRoot == null)
        {
            wallsRoot = new GameObject("InvisibleWalls_18x10");
            wallsRoot.layer = 2; // Ignore Raycast agar tidak mengganggu interaksi OverlapCircle
            createdNew = true;
        }

        // Jangan timpa posisi manual jika InvisibleWalls_18x10 sudah ada di scene
        if (createdNew)
        {
            wallsRoot.transform.position = new Vector3(areaCenter.x + wallsOffset.x, areaCenter.y + wallsOffset.y, 0f);
        }

        float halfW = areaSize.x * 0.5f; // 9
        float halfH = areaSize.y * 0.5f; // 5
        float halfT = wallThickness * 0.5f;

        // Buat 4 collider dinding tak terlihat mengelilingi area 18 x 10 tile
        ConfigureWall(wallsRoot.transform, "Wall_Top", new Vector2(0f, halfH + halfT), new Vector2(areaSize.x + wallThickness * 2f, wallThickness));
        ConfigureWall(wallsRoot.transform, "Wall_Bottom", new Vector2(0f, -halfH - halfT), new Vector2(areaSize.x + wallThickness * 2f, wallThickness));
        ConfigureWall(wallsRoot.transform, "Wall_Left", new Vector2(-halfW - halfT, 0f), new Vector2(wallThickness, areaSize.y));
        ConfigureWall(wallsRoot.transform, "Wall_Right", new Vector2(halfW + halfT, 0f), new Vector2(wallThickness, areaSize.y));
    }

    private void ConfigureWall(Transform parent, string wallName, Vector2 localPos, Vector2 size)
    {
        Transform wallTransform = parent.Find(wallName);
        GameObject wallObj;
        if (wallTransform == null)
        {
            wallObj = new GameObject(wallName);
            wallObj.transform.SetParent(parent, false);
        }
        else
        {
            wallObj = wallTransform.gameObject;
        }

        wallObj.layer = 2; // Ignore Raycast
        wallObj.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);

        BoxCollider2D col = wallObj.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = wallObj.AddComponent<BoxCollider2D>();
        }
        col.isTrigger = false;
        col.size = size;
        col.offset = Vector2.zero;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(areaCenter.x + wallsOffset.x, areaCenter.y + wallsOffset.y, 0f), new Vector3(areaSize.x, areaSize.y, 0f));
    }
}
