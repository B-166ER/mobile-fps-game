using System;
using System.Collections.Generic;
using UnityEngine;

public class bl_CameraRay : bl_CameraRayBase
{
    #region Public members
    public int CheckFrameRate = 5;
    public CastMethod castMethod = CastMethod.Box;
    [Range(0.1f, 10)] public float DistanceCheck = 2;
    public LayerMask DetectLayers;
    public Vector3 boxDimesion = new(0.15f, 0.15f, 0.1f);
    #endregion

    #region Public properties

    private bool isChecking = false;
    public override bool IsCurrentlyDetecting
    {
        get => isChecking;
        set
        {
            if (isChecking == value) return;

            isChecking = value;
            if (!isChecking)
            {
                UnDetectCurrentItem();
                UpdateRegisteredTrigger(null);
            }
        }
    }
    #endregion

    #region Private members
    private int currentFrame = 0;
    private RaycastHit RayHit;
    private IRayDetectable m_currentDetectedItem = null;
    private readonly List<byte> activers = new();
    private readonly Dictionary<string, Action<bool>> triggers = new();
    private string currentTriggerName;
    private byte increaseCounter = 0;
    #endregion

    /// <summary>
    /// 
    /// </summary>
    public override void OnUpdate()
    {
        if (!IsCurrentlyDetecting) { currentFrame = 0; return; }

        if (currentFrame == 0)
        {
            Fire();
        }
        currentFrame = (currentFrame + 1) % Mathf.Max(1, CheckFrameRate);
    }

    /// <summary>
    /// 
    /// </summary>
    void Fire()
    {
        bool detected = false;
        if (castMethod == CastMethod.Box || castMethod == CastMethod.Both)
        {
            detected = Physics.BoxCast(CachedTransform.position, boxDimesion, CachedTransform.forward,
                out RayHit, CachedTransform.rotation, RayDistance, DetectLayers, QueryTriggerInteraction.Ignore);
        }
        if ((castMethod == CastMethod.Ray || castMethod == CastMethod.Both) && !detected)
        {
            Ray r = new(CachedTransform.position, CachedTransform.forward);
            detected = Physics.Raycast(r, out RayHit, RayDistance, DetectLayers, QueryTriggerInteraction.Ignore);
        }

        if (detected)
        {
            OnHit();
            UpdateRegisteredTrigger(RayHit.collider);
        }
        else
        {
            // if the player was focusing in a item before, but not anymore
            UnDetectCurrentItem();
            UpdateRegisteredTrigger(null);
        }
    }

    /// <summary>
    /// When the player camera ray hit something in the map
    /// </summary>
    void OnHit()
    {
        if (RayHit.transform.TryGetComponent<IRayDetectable>(out var item))
        {
            if (m_currentDetectedItem != item)
            {
                // If the player was focusing another object before, let it know
                // that it is no longer being focused.
                m_currentDetectedItem?.OnUnDetectedByPlayer();
                m_currentDetectedItem = item;
            }

            // Preserve the interface's established continuous callback semantics.
            m_currentDetectedItem.OnRayDetectedByPlayer();
        }
        else
        {
            UnDetectCurrentItem();
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void UnDetectCurrentItem()
    {
        if (m_currentDetectedItem == null) return;

        m_currentDetectedItem.OnUnDetectedByPlayer();
        m_currentDetectedItem = null;
    }

    /// <summary>
    /// If you wanna detect when an object is in front of the local player view
    /// register a callback in this function
    /// </summary>
    public override byte AddTrigger(DetecableInfo info)
    {
        if (string.IsNullOrEmpty(info.Name) || triggers.ContainsKey(info.Name)) return 0;
        if (activers.Count >= byte.MaxValue + 1)
        {
            Debug.LogWarning("Camera ray cannot register more than 256 active requesters.");
            return 0;
        }

        byte assignedId = SetActiver(true, info.ID);
        if (!activers.Contains(assignedId)) return 0;

        triggers.Add(info.Name, info.Callback);
        return assignedId;
    }

    /// <summary>
    /// Make sure of remove the trigger when you don't need to detect it anymore.
    /// </summary>
    public override void RemoveTrigger(DetecableInfo info)
    {
        if (!triggers.TryGetValue(info.Name, out Action<bool> callback)) return;

        if (currentTriggerName == info.Name)
        {
            currentTriggerName = null;
            callback?.Invoke(false);
        }

        triggers.Remove(info.Name);
        SetActiver(false, info.ID);
    }

    /// <summary>
    /// 
    /// </summary>
    public override byte SetActiver(bool add, byte id)
    {
        if (add)
        {
            if (activers.Contains(id))
            {
                bool foundAvailableId = false;
                for (int i = 0; i <= byte.MaxValue; i++)
                {
                    increaseCounter++;
                    if (activers.Contains(increaseCounter)) continue;

                    id = increaseCounter;
                    foundAvailableId = true;
                    break;
                }

                if (!foundAvailableId)
                {
                    Debug.LogWarning("Camera ray cannot register more than 256 active requesters.");
                    return id;
                }
            }

            activers.Add(id);
            IsCurrentlyDetecting = true;
        }
        else
        {
            activers.Remove(id);
            if (activers.Count <= 0)
            {
                IsCurrentlyDetecting = false;
            }
        }
        return id;
    }

    /// <summary>
    /// Notifies named triggers only when the focused collider changes.
    /// </summary>
    private void UpdateRegisteredTrigger(Collider focusedCollider)
    {
        string nextTriggerName = null;
        if (focusedCollider != null && triggers.ContainsKey(focusedCollider.name))
        {
            nextTriggerName = focusedCollider.name;
        }

        if (currentTriggerName == nextTriggerName) return;

        if (currentTriggerName != null && triggers.TryGetValue(currentTriggerName, out Action<bool> previousCallback))
        {
            previousCallback?.Invoke(false);
        }

        currentTriggerName = nextTriggerName;
        if (currentTriggerName != null && triggers.TryGetValue(currentTriggerName, out Action<bool> currentCallback))
        {
            currentCallback?.Invoke(true);
        }
    }

    private float RayDistance => DistanceCheck + ExtraRayDistance;

    [Serializable]
    public enum CastMethod
    {
        Ray,
        Box,
        Both,
    }
}