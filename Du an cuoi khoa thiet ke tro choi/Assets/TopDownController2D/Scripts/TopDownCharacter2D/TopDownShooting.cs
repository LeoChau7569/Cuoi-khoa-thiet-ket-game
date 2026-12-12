using TopDownCharacter2D.Attacks;
using TopDownCharacter2D.Attacks.Range;
using TopDownCharacter2D.Controllers;
using TopDownCharacter2D.Stats;
using UnityEngine;

namespace TopDownCharacter2D
{
    /// <summary>
    ///     This class contains the logic for a shooting behaviour in a 2D context with a topdown view.
    ///     Survivor edit: it can now fire AUTOMATICALLY at the attack config's speed (delay), aiming at the nearest enemy,
    ///     while still listening to LookEvent so TopDownAimRotation keeps rotating the arm.
    /// </summary>
    [RequireComponent(typeof(TopDownCharacterController))]
    public class TopDownShooting : MonoBehaviour
    {
        [Header("Parameters")] [SerializeField] [Range(0.0f, 2f)] [Tooltip("The strength of the recoil after a shot")]
        private float recoilStrength = 1f;

        [SerializeField] [Tooltip("Define if the recoil is proportional to the size of the projectile")]
        private bool projectileSizeModifyRecoil = true;


        [SerializeField] [Tooltip("The start point of the projectiles")]
        private Transform projectileSpawnPosition;

        [Header("Auto Fire (Survivor)")]
        [SerializeField] [Tooltip("Fire automatically at the attack speed instead of waiting for player input")]
        private bool autoFire = true;

        [SerializeField] [Tooltip("The ranged attack to fire. Empty = use the attackConfig of the CharacterStatsHandler (if it is a ranged one)")]
        private RangedAttackConfig autoAttackConfig;

        [SerializeField] [Tooltip("Only enemies closer than this count as targets")]
        private float autoFireRange = 12f;

        [SerializeField] [Tooltip("true = only fire when an enemy is in range")]
        private bool onlyFireWhenEnemyInRange = true;

        [SerializeField] [Tooltip("true = ignore the manual attack event of the controller while auto fire is on (avoids double shots)")]
        private bool ignoreManualInput = true;

        [SerializeField] [Tooltip("Apply the recoil impulse to automatic shots (usually off for auto fire)")]
        private bool recoilOnAutoFire = false;

        private Vector2 _aimDirection = Vector2.right;
        private ProjectileManager projectileManager;
        private TopDownCharacterController _controller;
        private CharacterStatsHandler _stats;
        private Rigidbody2D _rb;
        private float _autoTimer = 0.3f;


        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _controller = GetComponent<TopDownCharacterController>();
            _stats = GetComponent<CharacterStatsHandler>();
        }

        private void Start()
        {
            projectileManager = ProjectileManager.instance;

            if (!(autoFire && ignoreManualInput))
            {
                _controller.OnAttackEvent.AddListener(OnShoot);
            }

            _controller.LookEvent.AddListener(OnAim);
        }

        private void Update()
        {
            if (!autoFire || Time.timeScale <= 0f)
            {
                return;
            }

            // Khi có WeaponManager (game Survivor đầy đủ) thì WeaponManager điều khiển việc bắn, tránh hai súng cùng bắn
            if (WeaponManager.Instance != null)
            {
                return;
            }

            RangedAttackConfig config = GetAutoConfig();
            if (config == null)
            {
                return;
            }

            _autoTimer -= Time.deltaTime;
            if (_autoTimer > 0f)
            {
                return;
            }

            Transform target = EnemySwarmManager.FindNearestEnemyFast(transform.position, autoFireRange);
            if (target == null && onlyFireWhenEnemyInRange)
            {
                _autoTimer = 0.1f;
                return;
            }

            if (target != null)
            {
                Vector2 dir = (Vector2) target.position - (Vector2) transform.position;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    // LookEvent also drives TopDownAimRotation (arm / sprite flip) and OnAim below
                    _controller.LookEvent.Invoke(dir.normalized);
                }
            }

            Shoot(config, recoilOnAutoFire);

            // Attack speed: config delay divided by the player's fire-rate multiplier
            float rate = PlayerStats.Instance != null
                ? Mathf.Clamp(PlayerStats.Instance.fireRateMultiplier, 0.5f, 3.6f)
                : 1f;
            _autoTimer = Mathf.Max(0.05f, config.delay) / rate;
        }

        private RangedAttackConfig GetAutoConfig()
        {
            if (autoAttackConfig != null)
            {
                return autoAttackConfig;
            }

            if (_stats != null && _stats.CurrentStats.attackConfig is RangedAttackConfig fromStats)
            {
                return fromStats;
            }

            return null;
        }

        /// <summary>
        ///     To call when the aim changes direction
        /// </summary>
        /// <param name="newAimDirection"> The new aim direction </param>
        public void OnAim(Vector2 newAimDirection)
        {
            _aimDirection = newAimDirection;
        }

        /// <summary>
        ///     To call when the player tries to shoot
        /// </summary>
        /// <param name="attackConfig"> The stats of the projectile to shoot </param>
        public void OnShoot(AttackConfig attackConfig)
        {
            // Melee (or other) configs are ignored here so ranged and melee can live on the same character
            if (!(attackConfig is RangedAttackConfig rangedAttackConfig))
            {
                return;
            }

            Shoot(rangedAttackConfig, true);
        }

        private void Shoot(RangedAttackConfig rangedAttackConfig, bool recoil)
        {
            if (projectileManager == null)
            {
                projectileManager = ProjectileManager.instance;
                if (projectileManager == null)
                {
                    return;
                }
            }

            float projectilesAngleSpace = rangedAttackConfig.multipleProjectilesAngle;
            float minAngle = -(rangedAttackConfig.numberOfProjectilesPerShot / 2f) * projectilesAngleSpace +
                             0.5f * rangedAttackConfig.multipleProjectilesAngle;

            for (int i = 0; i < rangedAttackConfig.numberOfProjectilesPerShot; i++)
            {
                float angle = minAngle + projectilesAngleSpace * i;
                float randomSpread = Random.Range(-rangedAttackConfig.spread, rangedAttackConfig.spread);
                angle += randomSpread;
                CreateProjectile(rangedAttackConfig, angle);
            }

            if (_rb != null && recoil)
            {
                AddRecoil(rangedAttackConfig);
            }
        }

        /// <summary>
        ///     Creates a projectile matching the projectile's parameters
        /// </summary>
        /// <param name="rangedAttackConfig"> the configuration of the projectile to shoot </param>
        /// <param name="angle"> Modification to the direction of the shot</param>
        private void CreateProjectile(RangedAttackConfig rangedAttackConfig, float angle)
        {
            projectileManager.ShootBullet(projectileSpawnPosition.position, RotateVector2(_aimDirection.normalized, angle),
                rangedAttackConfig);
        }

        /// <summary>
        ///     Rotates a Vector2 by a set amount of degrees
        /// </summary>
        /// <param name="v"> The vector to rotate </param>
        /// <param name="degrees"> The angle in degree </param>
        /// <returns></returns>
        private static Vector2 RotateVector2(Vector2 v, float degrees)
        {
            return Quaternion.Euler(0, 0, degrees) * v;
        }

        /// <summary>
        ///     Adds a recoil matching the size of the projectile
        /// </summary>
        /// <param name="rangedAttackConfig"> the configuration of the projectile shot </param>
        private void AddRecoil(RangedAttackConfig rangedAttackConfig)
        {
            if (projectileSizeModifyRecoil)
            {
                _rb.AddForce(-(_aimDirection * (rangedAttackConfig.size * recoilStrength * 100f)), ForceMode2D.Impulse);
            }
            else
            {
                _rb.AddForce(-(_aimDirection * (recoilStrength * 100f)), ForceMode2D.Impulse);
            }
        }
    }
}
