using System.Collections;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public Transform greenhouseTarget; 
    public float speed = 2f;
    
    [Header("Pengaturan Vision Cone")]
    public Transform visionCone; // Tarik objek VisionCone dari Hierarchy musuh ke sini
    public float visionConeOffset = 90f; // Ubah nilai ini (misal 0, 90, 180, atau -90) jika arah cahayanya melenceng

    [Header("Durasi Animasi State")]
    public float catchAnimationDuration = 0.75f; // Durasi animasi flashing saat menangkap pemain sebelum rewind
    public float deathAnimationDuration = 1.05f; // Durasi animasi terbakar (6 frame @ 6fps = 1 detik)
    public float walkStepInterval = 0.45f; // Interval suara langkah kaki musuh

    private float walkStepTimer = 0f;

    private bool isStopped = false;
    private bool isActionLocked = false;
    private Animator anim;
    private Collider2D bodyCollider;
    private Collider2D visionCollider;

    private void Start()
    {
        anim = GetComponentInChildren<Animator>();

        if (visionCone == null)
        {
            visionCone = transform.Find("VisionCone");
        }

        // Collider tubuh musuh (untuk masuk Greenhouse dan menginjak Trap)
        bodyCollider = GetComponent<Collider2D>();
        if (bodyCollider == null)
        {
            BoxCollider2D addedBody = gameObject.AddComponent<BoxCollider2D>();
            addedBody.isTrigger = true;
            addedBody.offset = new Vector2(0f, -0.1f);
            addedBody.size = new Vector2(0.55f, 0.75f);
            bodyCollider = addedBody;
        }

        // Collider penglihatan musuh (khusus mendeteksi Player)
        if (visionCone != null)
        {
            visionCollider = visionCone.GetComponent<Collider2D>();
        }

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnTimePhaseChanged += CheckSunlight;
        }

        AudioManager.Instance?.NotifyMonsterSpawned();
    }

    private void OnDestroy()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnTimePhaseChanged -= CheckSunlight;
        }

        AudioManager.Instance?.NotifyMonsterGone();
    }

    private void Update()
    {
        if (isActionLocked) return;

        // Hentikan pergerakan & animasi musuh sementara jika pemain menggunakan Time Seed (Pause 15 detik)
        if (TimeManager.Instance != null && TimeManager.Instance.isTimePaused)
        {
            if (anim != null)
            {
                anim.speed = 0f;
            }
            return;
        }
        else if (anim != null && anim.speed == 0f)
        {
            anim.speed = 1f;
        }

        if (!isStopped && greenhouseTarget != null)
        {
            Vector2 currentPos = transform.position;
            Vector2 targetPos = greenhouseTarget.position;

            // Bergerak ke arah target
            transform.position = Vector2.MoveTowards(currentPos, targetPos, speed * Time.deltaTime);

            // Menghitung vektor arah (kiri, kanan, atas, bawah)
            Vector2 direction = (targetPos - currentPos).normalized;

            // Mengirimkan nilai arah pergerakan ke Blend Tree Animator
            if (anim != null)
            {
                anim.SetFloat("MoveX", direction.x);
                anim.SetFloat("MoveY", direction.y);
            }

            // Memutar Vision Cone sesuai arah
            if (visionCone != null && direction != Vector2.zero)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                // Rotasi pada sumbu Z (2D)
                visionCone.rotation = Quaternion.AngleAxis(angle - visionConeOffset, Vector3.forward);
            }

            // Suara langkah musuh saat berjalan
            walkStepTimer -= Time.deltaTime;
            if (walkStepTimer <= 0f)
            {
                AudioManager.Instance?.PlayMonsterWalk();
                walkStepTimer = walkStepInterval;
            }
        }
    }

    private void CheckSunlight(TimeManager.TimeOfDay phase)
    {
        if (phase == TimeManager.TimeOfDay.Pagi && !isActionLocked)
        {
            Die();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandleTrigger(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        // Penting: karena VisionCone menyentuh Greenhouse/Trap lebih dulu daripada tubuh musuh,
        // OnTriggerStay2D memastikan aksi dieksekusi tepat saat bodyCollider benar-benar masuk area.
        HandleTrigger(collision);
    }

    private void HandleTrigger(Collider2D collision)
    {
        if (isActionLocked) return;

        if (collision.CompareTag("Player"))
        {
            // Player tertangkap jika masuk ke sight collider (visionCone) atau menyentuh tubuh musuh
            bool hitBySight = visionCollider != null && visionCollider.IsTouching(collision);
            bool hitByBody = bodyCollider != null && bodyCollider.IsTouching(collision);
            if (hitBySight || hitByBody)
            {
                CatchPlayer();
            }
        }
        else if (collision.CompareTag("Trap"))
        {
            // Trap hanya aktif jika tubuh musuh benar-benar menginjaknya (bukan terkena sight collider)
            if (!isStopped && bodyCollider != null && bodyCollider.IsTouching(collision))
            {
                isStopped = true;
                Destroy(collision.gameObject);
                AudioManager.Instance?.PlayMonsterStun();

                // Masuk ke state Stunned (2 frame) saat terkena jebakan
                if (anim != null)
                {
                    anim.speed = 1f;
                    anim.SetBool("IsStunned", true);
                }
                Debug.Log("Musuh terkena jebakan dan ter-stun hingga pagi!");
                GameModeManager.AddChallengeScore(150);
                NotificationUI.Show("Enemy trapped & stunned until morning!", NotificationUI.NotificationType.Success);
            }
        }
        else if (collision.CompareTag("Greenhouse"))
        {
            // Musuh harus benar-benar masuk ke Greenhouse dengan tubuhnya, bukan dengan sight collider
            if (bodyCollider != null && bodyCollider.IsTouching(collision))
            {
                DestroyCrops();
            }
        }
    }

    private void DisableAllColliders()
    {
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D col in colliders)
        {
            col.enabled = false;
        }
    }

    private void CatchPlayer()
    {
        if (isActionLocked) return;
        isActionLocked = true;
        isStopped = true;
        DisableAllColliders();

        StartCoroutine(CatchPlayerSequence());
    }

    private IEnumerator CatchPlayerSequence()
    {
        AudioManager.Instance?.PlayMonsterCatch();
        Debug.Log("Musuh menemukan pemain! Memainkan animasi catch (flashing)...");
        NotificationUI.Show("Caught by Chronowraith! Rewinding time...", NotificationUI.NotificationType.Danger);
        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool("IsStunned", false);
            anim.SetTrigger("CatchPlayer");
        }

        yield return new WaitForSeconds(catchAnimationDuration);

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.RewindTime(3);
        }
        Destroy(gameObject);
    }

    private void DestroyCrops()
    {
        if (isActionLocked) return;
        isActionLocked = true;
        isStopped = true;
        DisableAllColliders();
        AudioManager.Instance?.PlayMonsterDestroyPlants();

        Debug.Log("Musuh masuk area Greenhouse! Tanaman hancur!");
        NotificationUI.Show("Chronowraith entered the greenhouse! All crops destroyed!", NotificationUI.NotificationType.Danger);
        
        GameObject[] plantedCrops = GameObject.FindGameObjectsWithTag("Crop");
        foreach (GameObject crop in plantedCrops)
        {
            Destroy(crop);
        }
        
        Destroy(gameObject);
    }

    private void Die()
    {
        if (isActionLocked) return;
        isActionLocked = true;
        isStopped = true;
        DisableAllColliders();

        if (visionCone != null)
        {
            visionCone.gameObject.SetActive(false);
        }

        StartCoroutine(DeathBurnSequence());
    }

    private IEnumerator DeathBurnSequence()
    {
        AudioManager.Instance?.PlayMonsterDead();
        GameModeManager.AddChallengeScore(100);
        Debug.Log("Musuh terbakar sinar matahari!");
        NotificationUI.Show("Morning sunlight burned the Chronowraith!", NotificationUI.NotificationType.Success);
        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool("IsStunned", false);
            anim.SetTrigger("Die");
        }

        yield return new WaitForSeconds(deathAnimationDuration);
        Destroy(gameObject);
    }
}
