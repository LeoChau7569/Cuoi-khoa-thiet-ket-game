using TopDownCharacter2D.Attacks;
using TopDownCharacter2D.Attacks.Melee;
using TopDownCharacter2D.Controllers;
using TopDownCharacter2D.Stats;
using UnityEngine;

namespace TopDownCharacter2D
{
    /// <summary>
    ///     Handles the logic behind a close combat attack.
    ///     Survivor edit: it can now attack AUTOMATICALLY at the attack config's speed (delay) when an enemy is close,
    ///     while still listening to LookEvent so TopDownAimRotation keeps rotating the arm.
    /// </summary>
    [RequireComponent(typeof(TopDownCharacterController))]
    public class TopDownMelee : MonoBehaviour
    {
        [SerializeField] private GameObject attackObject;

        [SerializeField] [Tooltip("The pivot point of the attack")]
        private Transform attackPivot;

        [Header("Auto Attack (Survivor)")]
        [SerializeField] [Tooltip("Attack automatically at the attack speed instead of waiting for player input")]
        private bool autoAttack = true;

        [SerializeField] [Tooltip("The melee attack to use. Empty = use the attackConfig of the CharacterStatsHandler (if it is a melee one)")]
        private MeleeAttackConfig autoAttackConfig;

        [SerializeField] [Tooltip("An enemy must be closer than this to trigger a swing")]
        private float autoAttackRange = 2.6f;

        [SerializeField] [Tooltip("true = ignore the manual attack event of the controller while auto attack is on (avoids double swings)")]
        private bool ignoreManualInput = true;

        private Vector2 _attackDirection;
        private float _autoTimer = 0.3f;

        private TopDownCharacterController _controller;
        private CharacterStatsHandler _stats;

        private void Awake()
        {
            _controller = GetComponent<TopDownCharacterController>();
            _stats = GetComponent<CharacterStatsHandler>();
        }

        private void Start()
        {
            if (!(autoAttack && ignoreManualInput))
            {
                _controller.OnAttackEvent.AddListener(Attack);
            }

            _controller.LookEvent.AddListener(Rotate);
        }

        private void Update()
        {
            if (!autoAttack || Time.timeScale <= 0f)
            {
                return;
            }

            // Khi có WeaponManager (game Survivor đầy đủ) thì WeaponManager điều khiển nhịp đánh, tránh vung đôi
            if (WeaponManager.Instance != null)
            {
                return;
            }

            MeleeAttackConfig config = GetAutoConfig();
            if (config == null)
            {
                return;
            }

            _autoTimer -= Time.deltaTime;
            if (_autoTimer > 0f)
            {
                return;
            }

            Transform target = EnemySwarmManager.FindNearestEnemyFast(transform.position, autoAttackRange);
            if (target == null)
            {
                _autoTimer = 0.1f;
                return;
            }

            Vector2 dir = (Vector2) target.position - (Vector2) transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                // LookEvent also drives TopDownAimRotation (arm / sprite flip) and Rotate below
                _controller.LookEvent.Invoke(dir.normalized);
            }

            InstantiateAttack(config);

            // Attack speed: config delay divided by the player's fire-rate multiplier
            float rate = PlayerStats.Instance != null
                ? Mathf.Clamp(PlayerStats.Instance.fireRateMultiplier, 0.5f, 3.6f)
                : 1f;
            _autoTimer = Mathf.Max(0.05f, config.delay) / rate;
        }

        private MeleeAttackConfig GetAutoConfig()
        {
            if (autoAttackConfig != null)
            {
                return autoAttackConfig;
            }

            if (_stats != null && _stats.CurrentStats.attackConfig is MeleeAttackConfig fromStats)
            {
                return fromStats;
            }

            return null;
        }

        /// <summary>
        ///     Called by WeaponManager (through TopDownPlayerBridge.Swing) to perform one swing with a given config.
        ///     'damage' is the final damage, already including the game's stats.
        /// </summary>
        public void Swing(MeleeAttackConfig config, Vector2 direction, float damage)
        {
            if (config == null || attackObject == null || attackPivot == null)
            {
                return;
            }

            if (direction.sqrMagnitude > 0.0001f)
            {
                // LookEvent also drives TopDownAimRotation (arm / sprite flip) and Rotate above
                _controller.LookEvent.Invoke(direction.normalized);
            }

            InstantiateAttack(config, damage);
        }

        private void Attack(AttackConfig config)
        {
            if (!(config is MeleeAttackConfig))
            {
                return;
            }

            InstantiateAttack((MeleeAttackConfig) config);
        }

        private void Rotate(Vector2 rotation)
        {
            _attackDirection = rotation;
        }

        /// <summary>
        ///     Creates an attack object
        /// </summary>
        /// <param name="attackConfig"> The configuration on the melee attack</param>
        private void InstantiateAttack(MeleeAttackConfig attackConfig, float damageOverride = -1f)
        {
            attackPivot.localRotation = Quaternion.identity;
            GameObject obj = Instantiate(attackObject, attackPivot.position,
                Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, _attackDirection)), attackPivot);
            MeleeAttackController attackController = obj.GetComponent<MeleeAttackController>();
            attackController.InitializeAttack(attackConfig);

            // Survivor: let the swing damage enemies through the swarm grid (they have no HealthSystem)
            obj.AddComponent<MeleeSwarmAdapter>().Init(attackConfig, damageOverride);
        }
    }
}
