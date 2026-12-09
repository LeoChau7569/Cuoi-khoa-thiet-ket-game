using UnityEngine;

namespace TopDownCharacter2D.Attacks.Range
{
    /// <summary>
    ///     Handles the pool of projectiles and their creation
    /// </summary>
    public class ProjectileManager : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _impactParticleSystem;
        public static ProjectileManager instance;

        private ObjectPool _projectilesPool;

        private void Awake()
        {
            instance = this;
        }

        private void Start()
        {
            _projectilesPool = ObjectPool.sharedInstance;
        }

        public void CreateImpactParticlesAtPosition(Vector3 position, RangedAttackConfig config)
        {
            if (_impactParticleSystem == null)
            {
                return;
            }

            _impactParticleSystem.transform.position = position;
            ParticleSystem.EmissionModule em = _impactParticleSystem.emission;
            em.SetBurst(0, new ParticleSystem.Burst(0, Mathf.Ceil(config.size * 5f)));
            ParticleSystem.MainModule mainModule = _impactParticleSystem.main;
            mainModule.startSpeedMultiplier = config.size * 10f;
            _impactParticleSystem.Play();
        }

        /// <summary>
        ///     Create a projectile from the pool and initialize it
        /// </summary>
        /// <param name="startPosition"> The start position of the projectile</param>
        /// <param name="direction"> The direction of the projectile</param>
        /// <param name="config"> The parameters of the projectile to shoot</param>
        public void ShootBullet(Vector2 startPosition, Vector2 direction, RangedAttackConfig config)
        {
            if (_projectilesPool == null)
            {
                _projectilesPool = ObjectPool.sharedInstance;
            }

            GameObject projectileObject = _projectilesPool.GetPooledObject();
            if (projectileObject == null)
            {
                return;
            }

            projectileObject.transform.position = startPosition;
            RangedAttackController rangedAttack = projectileObject.GetComponent<RangedAttackController>();
            rangedAttack.InitializeAttack(direction, config, this);

            // Survivor: let the projectile damage enemies through the swarm grid (they have no HealthSystem)
            if (!projectileObject.TryGetComponent(out SwarmProjectileAdapter adapter))
            {
                adapter = projectileObject.AddComponent<SwarmProjectileAdapter>();
            }

            adapter.Arm(config);

            projectileObject.SetActive(true);
        }
    }
}
