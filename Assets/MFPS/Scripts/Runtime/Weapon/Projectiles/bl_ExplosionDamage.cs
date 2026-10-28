using MFPS.Audio;
using MFPS.Core.Motion;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class bl_ExplosionDamage : bl_ExplosionBase
{
    #region Public members
    [FormerlySerializedAs("m_Type")]
    public ExplosionType explosionType = ExplosionType.Normal;
    public float explosionDamage = 50f;
    public float explosionRadius = 50f;
    [Tooltip("Time to destroy this object after instantiate.\n0 = Not to auto destroy.")]
    public float DisappearIn = 3f;
    [Tooltip("Layers of colliders to detect to apply damage.")]
    public LayerMask detectLayers;
    public ShakerPresent shakerPresent;
    public string shakerKey = "explosion";
    #endregion

    #region Private members
    private BulletData cachedData;
    private MFPSPlayer creator;
    private float effectiveRadius = 3;
    private readonly Vector3[] offsets = new Vector3[] { Vector3.zero, new(0, 0.6f, 0), new(0, 0.15f, 0) };
    private Vector3 framePosition;
    private Collider[] overlapBuffer = new Collider[64];
    private readonly RaycastHit[] lineOfSightHits = new RaycastHit[64];
    private readonly Dictionary<int, ExplosionTarget> collisionTargets = new Dictionary<int, ExplosionTarget>(32);
    #endregion

    private struct ExplosionTarget
    {
        public IMFPSDamageable Damageable;
        public Transform Owner;
        public Vector3 ClosestPoint;
        public float DistanceSqr;
    }

    /// <summary>
    /// is not remote take damage
    /// </summary>
    void Start()
    {
        if (cachedData == null)
        {
            if (explosionType == ExplosionType.Level)
            {
                cachedData = new BulletData()
                {
                    MFPSActor = bl_GameManager.Instance.LocalActor,
                    isNetwork = false,
                    Damage = explosionDamage,
                    Position = transform.position,

                };
                creator = bl_MFPS.LocalPlayer.MFPSActor;
            }
            else
            {
                Debug.LogWarning("Explosion has not been initialized.");
                return;
            }
        }

        if (!cachedData.isNetwork)
        {
            DoDamage();
            ApplyShake();
        }

        if (DisappearIn > 0) Destroy(gameObject, DisappearIn);
    }

    /// <summary>
    /// 
    /// </summary>
    public override void InitExplosion(BulletData bulletData, MFPSPlayer fromPlayer)
    {
        cachedData = bulletData;
        creator = fromPlayer;
        if (cachedData.Damage > 0) explosionDamage = cachedData.Damage;
        explosionRadius = cachedData.Range;
        effectiveRadius = cachedData.EffectiveFiringRange;

        SetupAudio();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="radius"></param>
    public override void SetRadius(float radius)
    {
        explosionRadius = radius;
    }

    /// <summary>
    /// applying impact damage from the explosion to enemies
    /// </summary>
    private void DoDamage()
    {
        if (explosionType == ExplosionType.Shake)
            return;

        framePosition = transform.position;
        DoPlayersDamage();
        DoCollisionDamage();
    }

    /// <summary>
    /// Apply damage to the real players
    /// The splash calculation for players is due by distance instead of detect colliders
    /// due to its simpler and performs better.
    /// </summary>
    void DoPlayersDamage()
    {
        HashSet<Player> playersInRange = this.GetPlayersInRange();

        if (playersInRange == null || playersInRange.Count <= 0) return;

        foreach (Player player in playersInRange)
        {
            if (player == null) continue;

            GameObject p = FindPhotonPlayer(player);
            if (p == null) continue;

            var pt = p.transform;
            Vector3 pp = pt.position + Vector3.up;

            //check if there is an obstacle between player and explosion
            if (!ExplosionCanHitTarget(pt, offsets, pp)) continue;

            var pdm = p.transform.GetComponentInParent<bl_PlayerHealthManagerBase>();

            var odi = new DamageData
            {
                Damage = CalculatePlayerDamage(p.transform, player),
                OriginPosition = transform.position,
                From = creator.Name,
                IsHeadShot = false,
                Cause = (!creator.isRealPlayer) ? DamageCause.Bot : DamageCause.Explosion,
                MFPSActor = creator,
                ActorViewID = creator.ActorViewID,
            };
            odi.SetGunID(cachedData.WeaponID);

            pdm?.DoDamage(odi);
            bl_EventHandler.Weapon.onExplosiveDamage?.Invoke(odi);
        }
    }

    /// <summary>
    /// Apply damage to objects, items, bots, etc... if the collider is inside the explosion radius
    /// </summary>
    void DoCollisionDamage()
    {
        collisionTargets.Clear();
        int colliderCount = CollectOverlappingColliders();

        if (creator == null)
        {
            Debug.LogWarning("Explosion creator is null, damage data may be incorrect.");
        }

        for (int i = 0; i < colliderCount; i++)
        {
            Collider collider = overlapBuffer[i];
            if (collider == null || collider.isLocalPlayerCollider()) continue;
            if (!TryResolveDamageTarget(collider, out IMFPSDamageable damageable, out Transform owner, out int ownerId)) continue;

            Vector3 closestPoint = collider.ClosestPoint(framePosition);
            float distanceSqr = (closestPoint - framePosition).sqrMagnitude;
            if (collisionTargets.TryGetValue(ownerId, out ExplosionTarget existing) && existing.DistanceSqr <= distanceSqr) continue;

            collisionTargets[ownerId] = new ExplosionTarget
            {
                Damageable = damageable,
                Owner = owner,
                ClosestPoint = closestPoint,
                DistanceSqr = distanceSqr,
            };
        }

        var damageData = new DamageData()
        {
            OriginPosition = transform.position,
            MFPSActor = creator,
            ActorViewID = creator?.ActorViewID ?? 0,
            From = creator?.Name,
        };
        damageData.SetGunID(cachedData.WeaponID);
        damageData.Cause = (!creator?.isRealPlayer ?? true) ? DamageCause.Bot : DamageCause.Explosion;

        foreach (KeyValuePair<int, ExplosionTarget> pair in collisionTargets)
        {
            ExplosionTarget target = pair.Value;
            if (!ExplosionCanHitTarget(target.Owner, offsets, target.ClosestPoint)) continue;

            int damage = CalculateDamageAtPosition(target.ClosestPoint);
            if (damage < 1) continue;

            damageData.Damage = damage;
            target.Damageable.ReceiveDamage(damageData);
            bl_EventHandler.Weapon.onExplosiveDamage?.Invoke(damageData);
        }
    }

    private int CollectOverlappingColliders()
    {
        const int maximumColliderCapacity = 2048;
        while (true)
        {
            int count = Physics.OverlapSphereNonAlloc(framePosition, explosionRadius, overlapBuffer, detectLayers, QueryTriggerInteraction.Ignore);
            if (count < overlapBuffer.Length || overlapBuffer.Length >= maximumColliderCapacity) return count;
            Array.Resize(ref overlapBuffer, Mathf.Min(overlapBuffer.Length * 2, maximumColliderCapacity));
        }
    }

    private static bool TryResolveDamageTarget(Collider collider, out IMFPSDamageable damageable, out Transform owner, out int ownerId)
    {
        damageable = collider.GetComponent<IMFPSDamageable>();
        if (damageable == null && collider.attachedRigidbody != null)
            damageable = collider.attachedRigidbody.GetComponent<IMFPSDamageable>();
        if (damageable == null)
            damageable = collider.GetComponentInParent<IMFPSDamageable>();

        Component damageComponent = damageable as Component;
        if (damageComponent == null)
        {
            owner = null;
            ownerId = 0;
            return false;
        }
#if MFPS_VEHICLE
        if (damageable is MFPS.Runtime.Vehicles.bl_VehicleHitBox vehicleHitBox && vehicleHitBox.VehicleHealth != null)
        {
            owner = vehicleHitBox.VehicleHealth.transform;
            ownerId = vehicleHitBox.VehicleHealth.GetEntityIdSafe();
            return true;
        }
#endif

        if (damageable is bl_HitBoxBase hitBox && hitBox.hitBoxManager != null)
        {
            owner = hitBox.hitBoxManager.transform;
            ownerId = hitBox.hitBoxManager.GetEntityIdSafe();
            return true;
        }

        if (collider.attachedRigidbody != null)
        {
            owner = collider.attachedRigidbody.transform;
            ownerId = collider.attachedRigidbody.GetEntityIdSafe();
            return true;
        }

        owner = damageComponent.transform;
        ownerId = damageComponent.GetEntityIdSafe();
        return true;
    }

    /// <summary>
    /// When Explosion is local, and take player hit
    /// Send only shake movement
    /// </summary>
    void ApplyShake()
    {
        float influence = GetLocalInfluence();
        if (influence > 0 && shakerPresent != null)
        {
            bl_EventHandler.DoPlayerCameraShake(shakerPresent, "shakerKey", influence);
        }
    }

    /// <summary>
    /// calculate the damage it generates, based on the distance
    /// between the player and the explosion
    /// </summary>
    private int CalculatePlayerDamage(Transform trans, Player p)
    {
        if (p != null)
        {
            if (!isOneTeamMode)
            {
                if (bl_GameData.CoreSettings.SelfGrenadeDamage && p == bl_PhotonNetwork.LocalPlayer)
                {
                    // if the self damage is applied differently, calculate it here
                }
                else
                {
                    if (p.IsTeamMate())
                    {
                        return 0;
                    }
                }
            }
        }

        float distance = bl_UtilityHelper.Distance(framePosition, trans.position);
        if (distance < effectiveRadius) return (int)explosionDamage;

        // if the player is outside the effective radius, the damage will be reduced based on the distance of the explosion
        return Mathf.Clamp((int)(explosionDamage * ((explosionRadius - distance) / explosionRadius)), 0, (int)explosionDamage);
    }

    private int CalculateDamageAtPosition(Vector3 position)
    {
        float distance = Vector3.Distance(framePosition, position);
        if (distance < effectiveRadius) return (int)explosionDamage;
        return Mathf.Clamp((int)(explosionDamage * ((explosionRadius - distance) / explosionRadius)), 0, (int)explosionDamage);
    }

    /// <summary>
    /// Do a simple check to see if there's anything between the explosion and the collider target
    /// if that is the case, the explosion should not make any effect to the target.
    /// </summary>
    /// <param name="target"></param>
    /// <param name="offset"></param>
    /// <param name="targetPosition"></param>
    /// <param name="rootOnly"></param>
    /// <returns></returns>
    private bool ExplosionCanHitTarget(Transform target, Vector3[] offset, Vector3 targetPosition = default)
    {
        if (target == null) return false;
        if (targetPosition == default) targetPosition = target.position;

        Vector3 expOrigin = framePosition + (Vector3.up * 0.1f);
        for (int i = 0; i < offset.Length; i++)
        {
            Vector3 targetOffset = targetPosition + offset[i];
            if (HasClearExplosionPath(expOrigin, targetOffset, target)) return true;
        }

        return false;
    }

    private bool HasClearExplosionPath(Vector3 origin, Vector3 targetPosition, Transform targetOwner)
    {
        Vector3 direction = targetPosition - origin;
        float distance = direction.magnitude;
        if (distance <= 0.05f) return true;
        direction *= 1f / distance;

        int hitCount = Physics.RaycastNonAlloc(origin, direction, lineOfSightHits, distance,
            bl_GameData.TagsAndLayerSettings.ExplosionObstacles, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = lineOfSightHits[i].transform;
            if (hitTransform == null) continue;
            if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
            if (hitTransform == targetOwner || hitTransform.IsChildOf(targetOwner)) continue;
            return false;
        }

        return true;
    }

    /// <summary>
    /// get players who are within the range of the explosion
    /// </summary>
    /// <returns></returns>
    private HashSet<Player> GetPlayersInRange()
    {
        var list = new HashSet<Player>();
        Vector3 position = transform.position;
        foreach (var p in bl_PhotonNetwork.PlayerList)
        {
            GameObject player = FindPhotonPlayer(p);
            if (player == null)
                return null;

            float distance = bl_UtilityHelper.Distance(position, player.transform.position);
            if (!isOneTeamMode)
            {
                if (!creator.isRealPlayer)
                {
                    if (p.GetPlayerTeam() != creator.Team && (distance <= explosionRadius))
                    {
                        list.Add(p);
                    }
                }
                else
                {
                    if (p != bl_PhotonNetwork.LocalPlayer)
                    {
                        if (p.GetPlayerTeam() != bl_PhotonNetwork.LocalPlayer.GetPlayerTeam() && (distance <= explosionRadius))
                        {
                            list.Add(p);
                        }
                    }
                    else
                    {
                        if (bl_GameData.CoreSettings.SelfGrenadeDamage)
                        {
                            if (distance <= explosionRadius)
                            {
                                list.Add(p);
                            }
                        }
                    }
                }
            }
            else
            {
                if (p != bl_PhotonNetwork.LocalPlayer)
                {
                    if (distance <= explosionRadius)
                    {
                        list.Add(p);
                    }
                }
                else
                {
                    if (bl_GameData.CoreSettings.SelfGrenadeDamage)
                    {
                        if (distance <= explosionRadius)
                        {
                            list.Add(p);
                        }
                    }
                }
            }
        }
        return list;
    }

    /// <summary>
    /// Calculate if player local in explosion radius
    /// </summary>
    /// <returns></returns>
    private float GetLocalInfluence()
    {
        if (bl_MFPS.LocalPlayerReferences == null) return 0;

        Transform p = bl_MFPS.LocalPlayerReferences.transform;

        return bl_MathUtility.ExplosionInfluence(transform.position, p.position, explosionRadius * 0.5f, explosionRadius * 2, 1.5f);
    }

    /// <summary>
    /// 
    /// </summary>
    private void SetupAudio()
    {
        if (!TryGetComponent<AudioSource>(out var Source) || bl_AudioController.Instance == null) return;

        Source.spatialBlend = 1;
        Source.maxDistance = bl_AudioController.Instance.maxExplosionDistance;
        Source.rolloffMode = bl_AudioController.Instance.audioRolloffMode;
        Source.minDistance = bl_AudioController.Instance.maxExplosionDistance * 0.09f;
        Source.spatialize = true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, effectiveRadius);
    }

    [System.Serializable]
    public enum ExplosionType
    {
        Normal,
        Shake,
        Level
    }
}
