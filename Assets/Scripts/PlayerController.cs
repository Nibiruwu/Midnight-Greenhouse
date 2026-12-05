using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private class SortableEnvironmentAsset
    {
        public Collider2D collider;
        public SpriteRenderer renderer;
        public SpriteRenderer extraRenderer;
    }

    [Header("Pengaturan Karakter")]
    public float moveSpeed = 5f; // Kecepatan jalan pemain
    public float walkStepInterval = 0.34f; // Interval suara langkah kaki

    [Header("Pengaturan Sorting Layer terhadap Bangunan")]
    public int playerSortingOrder = 5;
    public int behindPlayerSortingOrder = 4;    // Saat garis bawah collider pemain di depan aset (pemain di depan)
    public int inFrontOfPlayerSortingOrder = 6; // Saat garis bawah collider pemain di belakang aset (pemain di belakang)

    [Header("Mask Area Player di dalam Greenhouse")]
    public SpriteMask greenhouseVisionMask;
    public float visionMaskActiveScale = 0.52f;
    public float visionMaskLerpSpeed = 12f;

    private float walkStepTimer = 0f;
    private float currentMaskScale = 0f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer playerSpriteRenderer;
    private Collider2D playerCollider;
    private Vector2 movement;

    private Collider2D greenhouseCollider;
    private SpriteRenderer greenhouseRenderer;

    private readonly List<SortableEnvironmentAsset> sortableAssets = new List<SortableEnvironmentAsset>();

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        playerSpriteRenderer = GetComponent<SpriteRenderer>();
        playerCollider = GetComponent<Collider2D>();

        if (playerSpriteRenderer != null)
        {
            playerSortingOrder = playerSpriteRenderer.sortingOrder > 0 ? playerSpriteRenderer.sortingOrder : playerSortingOrder;
            playerSpriteRenderer.sortingOrder = playerSortingOrder;
        }

        anim = GetComponent<Animator>();
        if (anim == null)
        {
            anim = GetComponentInChildren<Animator>();
        }

        if (greenhouseVisionMask == null)
        {
            greenhouseVisionMask = GetComponentInChildren<SpriteMask>(true);
        }
        if (greenhouseVisionMask != null)
        {
            greenhouseVisionMask.transform.localScale = Vector3.zero;
            greenhouseVisionMask.enabled = false;
        }

        // Pastikan titik interaksi tetap berada tepat di posisi pemain (tidak bergeser mengikuti arah hadap)
        PlayerInteraction interaction = GetComponent<PlayerInteraction>();
        if (interaction != null && interaction.interactionPoint != null)
        {
            interaction.interactionPoint.localPosition = new Vector3(0f, -0.1f, 0f);
        }

        CacheEnvironmentRenderers();
    }

    private void CacheEnvironmentRenderers()
    {
        sortableAssets.Clear();

        // 1. Greenhouse
        GameObject greenhouseObj = GameObject.FindGameObjectWithTag("Greenhouse");
        if (greenhouseObj == null) greenhouseObj = GameObject.Find("Greenhouse");
        if (greenhouseObj != null)
        {
            greenhouseCollider = greenhouseObj.GetComponent<Collider2D>();
            greenhouseRenderer = greenhouseObj.GetComponent<SpriteRenderer>();

            if (greenhouseRenderer != null)
            {
                // Hanya Greenhouse yang terpengaruh SpriteMask agar isi Greenhouse terlihat jelas di sekitar pemain
                greenhouseRenderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;

                if (greenhouseCollider != null)
                {
                    sortableAssets.Add(new SortableEnvironmentAsset
                    {
                        collider = greenhouseCollider,
                        renderer = greenhouseRenderer
                    });
                }
            }
        }

        // 2. Posjaga / Bed
        GameObject postObj = GameObject.FindGameObjectWithTag("Bed");
        if (postObj == null) postObj = GameObject.Find("Bed");
        SpriteRenderer posjagaExtra = null;
        GameObject posjagaExtraObj = GameObject.Find("Posjaga");
        if (posjagaExtraObj != null)
        {
            posjagaExtra = posjagaExtraObj.GetComponent<SpriteRenderer>();
        }

        if (postObj != null)
        {
            Collider2D postCol = postObj.GetComponent<Collider2D>();
            SpriteRenderer postRend = postObj.GetComponent<SpriteRenderer>();
            if (postCol != null && postRend != null)
            {
                sortableAssets.Add(new SortableEnvironmentAsset
                {
                    collider = postCol,
                    renderer = postRend,
                    extraRenderer = posjagaExtra
                });
            }
        }

        // 3. Aset bangunan/prop lain di dalam scene yang memiliki SpriteRenderer & Collider2D
        SpriteRenderer[] allRenderers = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        foreach (SpriteRenderer sr in allRenderers)
        {
            if (sr == null || sr == playerSpriteRenderer || sr == greenhouseRenderer) continue;
            if (postObj != null && sr.gameObject == postObj) continue;
            if (posjagaExtra != null && sr == posjagaExtra) continue;
            if (sr.CompareTag("Player") || sr.CompareTag("Crop") || sr.CompareTag("Trap")) continue;
            if (sr.GetComponent<EnemyController>() != null) continue;
            if (sr.GetComponent<Crop>() != null || sr.GetComponent<Trap>() != null) continue;

            Collider2D col = sr.GetComponent<Collider2D>();
            if (col == null) continue;

            sortableAssets.Add(new SortableEnvironmentAsset
            {
                collider = col,
                renderer = sr
            });
        }
    }

    private void Update()
    {
        if (PauseMenuUI.IsPaused)
        {
            movement = Vector2.zero;
            UpdateAnimation();
            return;
        }

        float x = 0f;
        float y = 0f;

        if (KeybindManager.GetKeyHeld(KeybindManager.GameAction.MoveLeft) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (KeybindManager.GetKeyHeld(KeybindManager.GameAction.MoveRight) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        if (KeybindManager.GetKeyHeld(KeybindManager.GameAction.MoveDown) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
        if (KeybindManager.GetKeyHeld(KeybindManager.GameAction.MoveUp) || Input.GetKey(KeyCode.UpArrow)) y += 1f;

        movement.x = x;
        movement.y = y;

        UpdateAnimation();
        UpdateWalkAudio();
    }

    private void UpdateWalkAudio()
    {
        if (movement.sqrMagnitude > 0.01f)
        {
            walkStepTimer -= Time.deltaTime;
            if (walkStepTimer <= 0f)
            {
                AudioManager.Instance?.PlayPlayerWalk();
                walkStepTimer = walkStepInterval;
            }
        }
        else
        {
            walkStepTimer = 0.05f;
        }
    }

    private void FixedUpdate()
    {
        if (PauseMenuUI.IsPaused) return;

        rb.MovePosition(rb.position + movement.normalized * moveSpeed * Time.fixedDeltaTime);
    }

    private void LateUpdate()
    {
        UpdateBuildingSortingOrders();
        UpdateGreenhouseVisionMask();
    }

    private void UpdateBuildingSortingOrders()
    {
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.sortingOrder = playerSortingOrder;
        }

        // Gunakan garis batas bawah collider pemain untuk dibandingkan terhadap garis bawah collider aset lain
        float playerLowerColliderY = playerCollider != null ? playerCollider.bounds.min.y : transform.position.y;

        for (int i = 0; i < sortableAssets.Count; i++)
        {
            SortableEnvironmentAsset asset = sortableAssets[i];
            if (asset.renderer == null || asset.collider == null) continue;

            float assetLowerColliderY = asset.collider.bounds.min.y;

            // Jika garis bawah collider pemain berada di atas (di belakang) garis bawah collider aset -> pemain dirender di BELAKANG aset
            int targetOrder = (playerLowerColliderY > assetLowerColliderY)
                ? inFrontOfPlayerSortingOrder
                : behindPlayerSortingOrder;

            asset.renderer.sortingOrder = targetOrder;
            if (asset.extraRenderer != null)
            {
                asset.extraRenderer.sortingOrder = targetOrder;
            }
        }
    }

    private void UpdateGreenhouseVisionMask()
    {
        if (greenhouseVisionMask == null || greenhouseRenderer == null) return;

        bool greenhouseInFront = greenhouseRenderer.sortingOrder > playerSortingOrder;
        Bounds ghVisualBounds = greenhouseRenderer.bounds;
        ghVisualBounds.Expand(0.35f);

        Vector3 checkPoint = playerCollider != null ? playerCollider.bounds.center : transform.position;
        bool shouldMask = greenhouseInFront && ghVisualBounds.Contains(new Vector3(checkPoint.x, checkPoint.y, ghVisualBounds.center.z));

        float targetScale = shouldMask ? visionMaskActiveScale : 0f;
        currentMaskScale = Mathf.Lerp(currentMaskScale, targetScale, Time.deltaTime * visionMaskLerpSpeed);

        if (currentMaskScale < 0.01f && !shouldMask)
        {
            currentMaskScale = 0f;
            if (greenhouseVisionMask.enabled) greenhouseVisionMask.enabled = false;
        }
        else
        {
            if (!greenhouseVisionMask.enabled) greenhouseVisionMask.enabled = true;
        }

        greenhouseVisionMask.transform.localScale = new Vector3(currentMaskScale, currentMaskScale, 1f);
    }

    private void UpdateAnimation()
    {
        if (anim == null) return;

        bool isMoving = movement.sqrMagnitude > 0.01f;
        anim.SetBool("IsMoving", isMoving);

        if (isMoving)
        {
            anim.SetFloat("MoveX", movement.x);
            anim.SetFloat("MoveY", movement.y);
        }
    }
}
