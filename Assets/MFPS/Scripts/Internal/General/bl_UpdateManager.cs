using System;
using System.Collections.Generic;
using UnityEngine;

namespace MFPS.Internal
{
    public class bl_UpdateManager : MonoBehaviour
    {
        public float SlowUpdateTime = 0.5f;

        private int regularUpdateCount = 0;
        private int fixedUpdateCount = 0;
        private int lateUpdateCount = 0;
        private int slowUpdateCount = 0;

        private bl_MonoBehaviour[] regularArray = new bl_MonoBehaviour[16];
        private bl_MonoBehaviour[] fixedArray = new bl_MonoBehaviour[16];
        private bl_MonoBehaviour[] lateArray = new bl_MonoBehaviour[16];
        private bl_MonoBehaviour[] slowArray = new bl_MonoBehaviour[16];

        private bool initialized = false;
        private float lastSlowCall = 0;
        private readonly Dictionary<Type, UpdateMethodFlags> updateMethodCache = new(32);

        [Flags]
        private enum UpdateMethodFlags : byte
        {
            None = 0,
            Update = 1 << 0,
            FixedUpdate = 1 << 1,
            LateUpdate = 1 << 2,
            SlowUpdate = 1 << 3,
        }

        /// <summary>
        /// Called when the update manager is ready
        /// </summary>
        public static Action onReady;

        private static bl_UpdateManager _instance;
        public static bl_UpdateManager Instance
        {
            get
            {
                if (_instance == null) { _instance = FindAnyObjectByType<bl_UpdateManager>(); }
                return _instance;
            }
        }

        public static bool AddItem(bl_MonoBehaviour behaviour)
        {
            if (behaviour == null || Instance == null) return false;

            Instance.AddItemToArray(behaviour);
            return true;
        }

        public static void RemoveSpecificItem(bl_MonoBehaviour behaviour)
        {
            Instance?.RemoveItemFromArray(behaviour);
        }

        public static void RemoveSpecificItemAndDestroyIt(bl_MonoBehaviour behaviour)
        {
            if (behaviour == null) return;

            Instance?.RemoveItemFromArray(behaviour);
            Destroy(behaviour.gameObject);
        }

        private void Awake()
        {
            onReady?.Invoke();
        }

        private void Start()
        {
            initialized = true;
        }

        private void OnDestroy()
        {
            ClearArray(ref regularArray, ref regularUpdateCount);
            ClearArray(ref fixedArray, ref fixedUpdateCount);
            ClearArray(ref lateArray, ref lateUpdateCount);
            ClearArray(ref slowArray, ref slowUpdateCount);
        }

        private void AddItemToArray(bl_MonoBehaviour behaviour)
        {
            if (behaviour == null) return;

            var type = behaviour.GetType();
            if (!updateMethodCache.TryGetValue(type, out UpdateMethodFlags flags))
            {
                flags = GetUpdateMethodFlags(type);
                updateMethodCache.Add(type, flags);
            }

            if ((flags & UpdateMethodFlags.Update) != 0)
            {
                AddToArray(ref regularArray, ref regularUpdateCount, behaviour);
            }
            if ((flags & UpdateMethodFlags.FixedUpdate) != 0)
            {
                AddToArray(ref fixedArray, ref fixedUpdateCount, behaviour);
            }
            if ((flags & UpdateMethodFlags.SlowUpdate) != 0)
            {
                AddToArray(ref slowArray, ref slowUpdateCount, behaviour);
            }
            if ((flags & UpdateMethodFlags.LateUpdate) != 0)
            {
                AddToArray(ref lateArray, ref lateUpdateCount, behaviour);
            }
        }

        private static UpdateMethodFlags GetUpdateMethodFlags(Type type)
        {
            UpdateMethodFlags flags = UpdateMethodFlags.None;
            Type baseType = typeof(bl_MonoBehaviour);

            if (type.GetMethod(nameof(bl_MonoBehaviour.OnUpdate)).DeclaringType != baseType)
                flags |= UpdateMethodFlags.Update;
            if (type.GetMethod(nameof(bl_MonoBehaviour.OnFixedUpdate)).DeclaringType != baseType)
                flags |= UpdateMethodFlags.FixedUpdate;
            if (type.GetMethod(nameof(bl_MonoBehaviour.OnLateUpdate)).DeclaringType != baseType)
                flags |= UpdateMethodFlags.LateUpdate;
            if (type.GetMethod(nameof(bl_MonoBehaviour.OnSlowUpdate)).DeclaringType != baseType)
                flags |= UpdateMethodFlags.SlowUpdate;

            return flags;
        }

        private void AddToArray(ref bl_MonoBehaviour[] array, ref int count, bl_MonoBehaviour item)
        {
            if (count == array.Length)
            {
                System.Array.Resize(ref array, array.Length * 2);
            }
            array[count] = item;
            count++;
        }

        private void RemoveItemFromArray(bl_MonoBehaviour behaviour)
        {
            RemoveFromArray(ref regularArray, ref regularUpdateCount, behaviour);
            RemoveFromArray(ref fixedArray, ref fixedUpdateCount, behaviour);
            RemoveFromArray(ref slowArray, ref slowUpdateCount, behaviour);
            RemoveFromArray(ref lateArray, ref lateUpdateCount, behaviour);
        }

        private void RemoveFromArray(ref bl_MonoBehaviour[] array, ref int count, bl_MonoBehaviour item)
        {
            if (item == null) return;

            for (int i = 0; i < count; i++)
            {
                if (array[i] == item)
                {
                    RemoveAt(array, ref count, i);
                    return;
                }
            }
        }

        private static void RemoveAt(bl_MonoBehaviour[] array, ref int count, int index)
        {
            int elementsToMove = count - index - 1;
            if (elementsToMove > 0) Array.Copy(array, index + 1, array, index, elementsToMove);
            array[--count] = null;
        }

        private void ClearArray(ref bl_MonoBehaviour[] array, ref int count)
        {
            Array.Clear(array, 0, count);
            count = 0;
        }

        private void Update()
        {
            if (!initialized) return;

            int i = 0;
            while (i < regularUpdateCount)
            {
                bl_MonoBehaviour behaviour = regularArray[i];
                if (behaviour == null)
                {
                    RemoveAt(regularArray, ref regularUpdateCount, i);
                    continue;
                }

                if (behaviour.isActiveAndEnabled) behaviour.OnUpdate();
                if (i < regularUpdateCount && ReferenceEquals(regularArray[i], behaviour)) i++;
            }

            SlowUpdate();
        }

        private void SlowUpdate()
        {
            if ((Time.time - lastSlowCall) < SlowUpdateTime) return;

            lastSlowCall = Time.time;
            int i = 0;
            while (i < slowUpdateCount)
            {
                bl_MonoBehaviour behaviour = slowArray[i];
                if (behaviour == null)
                {
                    RemoveAt(slowArray, ref slowUpdateCount, i);
                    continue;
                }

                if (behaviour.isActiveAndEnabled) behaviour.OnSlowUpdate();
                if (i < slowUpdateCount && ReferenceEquals(slowArray[i], behaviour)) i++;
            }
        }

        private void FixedUpdate()
        {
            if (!initialized) return;

            int i = 0;
            while (i < fixedUpdateCount)
            {
                bl_MonoBehaviour behaviour = fixedArray[i];
                if (behaviour == null)
                {
                    RemoveAt(fixedArray, ref fixedUpdateCount, i);
                    continue;
                }

                if (behaviour.isActiveAndEnabled) behaviour.OnFixedUpdate();
                if (i < fixedUpdateCount && ReferenceEquals(fixedArray[i], behaviour)) i++;
            }
        }

        private void LateUpdate()
        {
            if (!initialized) return;

            int i = 0;
            while (i < lateUpdateCount)
            {
                bl_MonoBehaviour behaviour = lateArray[i];
                if (behaviour == null)
                {
                    RemoveAt(lateArray, ref lateUpdateCount, i);
                    continue;
                }

                if (behaviour.isActiveAndEnabled) behaviour.OnLateUpdate();
                if (i < lateUpdateCount && ReferenceEquals(lateArray[i], behaviour)) i++;
            }
        }
    }
}
