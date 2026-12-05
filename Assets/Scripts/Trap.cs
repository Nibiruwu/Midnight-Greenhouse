using UnityEngine;

public class Trap : MonoBehaviour
{
    [Header("Pengaturan Kadaluarsa")]
    public int daysToExpire = 1; // Kadaluarsa 1 hari setelah dipasang (saat pagi berikutnya tiba)
    private int daysActive = 0;

    public int GetDaysActive()
    {
        return daysActive;
    }

    public void SetDaysActive(int days)
    {
        daysActive = Mathf.Max(0, days);
    }

    private void Start()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnDayChanged += CheckExpiration;
        }
    }

    private void OnDestroy()
    {
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.OnDayChanged -= CheckExpiration;
        }
    }

    private void CheckExpiration(int currentDay)
    {
        daysActive++;
        if (daysActive >= daysToExpire)
        {
            Debug.Log("Jebakan telah kadaluarsa (1 hari setelah dipasang) dan hancur.");
            NotificationUI.Show("A placed trap has expired.", NotificationUI.NotificationType.Warning);
            Destroy(gameObject);
        }
    }
}
