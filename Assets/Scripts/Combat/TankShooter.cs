using System.Collections.Generic;
using UnityEngine;

public class TankShooter : MonoBehaviour
{
    [SerializeField] private TankConfig config;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Collider ownerCollider;

    private float nextFireTime;
    private readonly List<Projectile> activeProjectiles = new List<Projectile>();

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            TryShoot();
    }

    private void TryShoot()
    {
        if (config == null ||
            config.projectilePrefab == null ||
            firePoint == null ||
            ownerCollider == null)
        {
            Debug.LogWarning(
                "TankShooter налаштований не повністю."
            );
            return;
        }

        if (Time.time < nextFireTime)
            return;

        activeProjectiles.RemoveAll(projectile => projectile == null);
        if (activeProjectiles.Count >= config.maxActiveProjectiles)
            return;

        Projectile projectile = Instantiate(
            config.projectilePrefab,
            firePoint.position,
            firePoint.rotation
        );

        projectile.transform.localScale *= config.projectileScale;
        projectile.Initialize(
            config.damage,
            config.projectileSpeed,
            config.projectileLifetime,
            ownerCollider
        );

        activeProjectiles.Add(projectile);
        nextFireTime = Time.time + config.fireCooldown;
    }
}
