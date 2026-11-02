using UnityEngine;
using System.Collections.Generic;
using System;


#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public class CameraPosition
{
    public string name = "Camera Position";
    public Vector3 position;
    public Quaternion rotation;
    
    public CameraPosition(string name, Vector3 pos, Quaternion rot)
    {
        this.name = name;
        this.position = pos;
        this.rotation = rot;
    }
}

[ExecuteAlways]
public class CalibrationScene : MonoBehaviour
{
    [HideInInspector] public float angle = 0;

    public Transform model;
    public Camera sceneCamera;
    [SerializeField] private Transform modelPivot = null;
    [SerializeField] [Range(0.1f, 1f)] private float viewportFillPercentage = 0.7f;
    [SerializeField] private float rotationSensitivity = 0.5f;
    [SerializeField] private List<CameraPosition> cameraPositions = new List<CameraPosition>();
    [SerializeField] private float transitionDuration = 1f;
    [SerializeField] private Vector2 buttonSize = new Vector2(100, 30);
    
    private Vector3 rot = Vector3.zero;
    private Vector3 bottomPoint;
    private bool isDragging = false;
    private float lastMouseX = 0f;
    
    // Camera transition state
    private bool isTransitioning = false;
    private Vector3 transitionStartPos;
    private Quaternion transitionStartRot;
    private Vector3 transitionTargetPos;
    private Quaternion transitionTargetRot;
    private float transitionProgress = 0f;
    private float lastTransitionTime = 0f;

#if UNITY_EDITOR
    private void OnEnable()
    {
        UnityEditor.EditorApplication.update += EditorUpdate;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.update -= EditorUpdate;
    }

    /// <summary>
    /// Editor update callback for smooth transitions in edit mode
    /// </summary>
    private void EditorUpdate()
    {
        if (!Application.isPlaying && isTransitioning)
        {
            UpdateCameraTransition();
        }
    }
#endif

    /// <summary>
    /// Renders the angle control slider with responsive sizing and handles mouse/drag interactions
    /// </summary>
    private void OnGUI()
    {
        Event currentEvent = Event.current;
        
        // Make slider size relative to screen resolution (20% of screen width, min 150px, max 400px)
        float sliderWidth = Mathf.Clamp(Screen.width * 0.2f, 150f, 400f);
        float sliderHeight = 20f;
        float bottomMargin = 50f;
        Rect sliderRect = new Rect(Screen.width / 2 - sliderWidth / 2, Screen.height - bottomMargin, sliderWidth, sliderHeight);
        angle = GUI.HorizontalSlider(sliderRect, angle, -180, 180);

        // Draw camera position buttons
        if (sceneCamera != null)
        {
            DrawCameraPositionButtons();
        }

        // Handle mouse drag rotation (only when not over the slider)
        if (!sliderRect.Contains(currentEvent.mousePosition))
        {
            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0)
            {
                isDragging = true;
                lastMouseX = currentEvent.mousePosition.x;
                currentEvent.Use();
            }
            else if (currentEvent.type == EventType.MouseDrag && currentEvent.button == 0 && isDragging)
            {
                float deltaX = currentEvent.mousePosition.x - lastMouseX;
                angle += deltaX * rotationSensitivity;
                angle = Mathf.Clamp(angle, -180f, 180f);
                lastMouseX = currentEvent.mousePosition.x;
                currentEvent.Use();
            }
            else if (currentEvent.type == EventType.MouseUp && currentEvent.button == 0)
            {
                isDragging = false;
                currentEvent.Use();
            }
        }

        // Handle drag and drop in game view
#if UNITY_EDITOR
        HandleDragAndDropInGameView(currentEvent);
#endif

        if (modelPivot != null)
        {
            rot.y = -angle;
            modelPivot.localEulerAngles = rot;
        }
    }

    /// <summary>
    /// Draws buttons for each camera position in a vertical list on the left side of the screen
    /// </summary>
    private void DrawCameraPositionButtons()
    {
        if (sceneCamera == null || cameraPositions.Count == 0) return;

        // Define button layout parameters
        float buttonWidth = 120f;
        float buttonHeight = 25f;
        float buttonSpacing = 5f;
        float leftMargin = 10f;
        float topMargin = 10f;

        for (int i = 0; i < cameraPositions.Count; i++)
        {
            CameraPosition camPos = cameraPositions[i];
            
            // Calculate button position in vertical list
            float buttonY = topMargin + (i * (buttonHeight + buttonSpacing));
            Rect buttonRect = new Rect(leftMargin, buttonY, buttonWidth, buttonHeight);
            
            // Draw button
            if (GUI.Button(buttonRect, camPos.name))
            {
                TransitionToPosition(i);
            }
        }
    }

    /// <summary>
    /// Initiates a smooth transition to the specified camera position
    /// </summary>
    private void TransitionToPosition(int index)
    {
        if (sceneCamera == null || index < 0 || index >= cameraPositions.Count) return;

        CameraPosition targetPos = cameraPositions[index];
        
        transitionStartPos = sceneCamera.transform.position;
        transitionStartRot = sceneCamera.transform.rotation;
        transitionTargetPos = targetPos.position;
        transitionTargetRot = targetPos.rotation;
        transitionProgress = 0f;
        isTransitioning = true;
        
#if UNITY_EDITOR
        lastTransitionTime = (float)UnityEditor.EditorApplication.timeSinceStartup;
#else
        lastTransitionTime = Time.time;
#endif
    }

    /// <summary>
    /// Update camera transition
    /// </summary>
    private void Update()
    {
        // Only use Update in play mode; edit mode uses EditorUpdate
        if (Application.isPlaying && isTransitioning)
        {
            UpdateCameraTransition();
        }
    }

    /// <summary>
    /// Updates the camera transition with ease-out effect
    /// </summary>
    private void UpdateCameraTransition()
    {
        if (!isTransitioning || sceneCamera == null) return;

        // Calculate delta time based on mode
        float currentTime;
        float deltaTime;
        
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            currentTime = (float)UnityEditor.EditorApplication.timeSinceStartup;
            deltaTime = currentTime - lastTransitionTime;
            lastTransitionTime = currentTime;
        }
        else
        {
            deltaTime = Time.deltaTime;
        }
#else
        deltaTime = Time.deltaTime;
#endif

        transitionProgress += deltaTime / transitionDuration;
        
        if (transitionProgress >= 1f)
        {
            // Transition complete
            sceneCamera.transform.position = transitionTargetPos;
            sceneCamera.transform.rotation = transitionTargetRot;
            isTransitioning = false;
            transitionProgress = 1f;
        }
        else
        {
            // Apply ease-out cubic easing
            float t = EaseOutCubic(transitionProgress);
            
            // Interpolate position and rotation
            sceneCamera.transform.position = Vector3.Lerp(transitionStartPos, transitionTargetPos, t);
            sceneCamera.transform.rotation = Quaternion.Slerp(transitionStartRot, transitionTargetRot, t);
        }
        
#if UNITY_EDITOR
        // Force scene view to repaint in edit mode
        if (!Application.isPlaying)
        {
            UnityEditor.SceneView.RepaintAll();
        }
#endif
    }

    /// <summary>
    /// Ease-out cubic interpolation function
    /// </summary>
    private float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

#if UNITY_EDITOR
    /// <summary>
    /// Gets the count of camera positions (for editor use)
    /// </summary>
    public int CameraPositionCount => cameraPositions.Count;

    /// <summary>
    /// Adds a new camera position to the list (for editor use)
    /// </summary>
    public void AddCameraPosition(string name, Vector3 position, Quaternion rotation)
    {
        cameraPositions.Add(new CameraPosition(name, position, rotation));
    }
#endif

    /// <summary>
    /// 
    /// </summary>
    /// <param name="go"></param>
    public void SetModel(GameObject go)
    {
        model = go.transform;
        model.parent = modelPivot;
    }

#if UNITY_EDITOR
    /// <summary>
    /// Handles drag and drop operations in the game view window
    /// </summary>
    private void HandleDragAndDropInGameView(Event evt)
    {
        switch (evt.type)
        {
            case EventType.DragUpdated:
                if (UnityEditor.DragAndDrop.objectReferences.Length > 0)
                {
                    UnityEditor.DragAndDrop.visualMode = UnityEditor.DragAndDropVisualMode.Copy;
                    evt.Use();
                }
                break;

            case EventType.DragPerform:
                if (UnityEditor.DragAndDrop.objectReferences.Length > 0)
                {
                    UnityEditor.DragAndDrop.AcceptDrag();
                    
                    foreach (var draggedObject in UnityEditor.DragAndDrop.objectReferences)
                    {
                        GameObject prefab = draggedObject as GameObject;
                        if (prefab != null)
                        {
                            ProcessDroppedModel(prefab);
                            break; // Only process the first valid GameObject
                        }
                    }
                    
                    evt.Use();
                }
                break;
        }
    }

    /// <summary>
    /// Processes a dropped model GameObject (instantiates if prefab, uses directly if scene object)
    /// </summary>
    private void ProcessDroppedModel(GameObject drop)
    {
        if (drop == null) return;

        // Check if the gameobject is a prefab
        bool isPrefab = UnityEditor.PrefabUtility.IsPartOfAnyPrefab(drop);
        bool isPrefabInstance = UnityEditor.PrefabUtility.IsPartOfPrefabInstance(drop);

        if (!isPrefab || isPrefabInstance)
        {
            SetModel(drop);
            CenterModel();
            return;
        }

        var instance = UnityEditor.PrefabUtility.InstantiatePrefab(drop) as GameObject;
        SetModel(instance);
        CenterModel();
    }
#endif

    /// <summary>
    /// Centers and scales the model to fit within the camera view
    /// </summary>
    public void CenterModel()
    {
        if (model == null) return;

        modelPivot.eulerAngles = Vector3.zero;
        angle = 0;
        model.position = Vector3.zero;
        model.rotation = Quaternion.identity;
        model.localScale = Vector3.one;

        var bound = CalculateBounds(model);
        if (bound.size == Vector3.zero) return;

        // Calculate the maximum dimension of the model
        float maxDimension = Mathf.Max(bound.size.x, bound.size.y, bound.size.z);

        float targetSize = 1f;

        // If camera is assigned, calculate target size based on camera frustum
        if (sceneCamera != null)
        {
            // Calculate the distance from camera to model pivot
            float distance = Vector3.Distance(sceneCamera.transform.position, modelPivot.position);
            
            // Calculate the visible height at the model's distance
            float frustumHeight = 2.0f * distance * Mathf.Tan(sceneCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float frustumWidth = frustumHeight * sceneCamera.aspect;
            
            // Use the smaller dimension to ensure the model fits in view
            float visibleSize = Mathf.Min(frustumHeight, frustumWidth) * viewportFillPercentage;
            targetSize = visibleSize;
        }
        else
        {
            // Fallback to original behavior if no camera is assigned
            targetSize = 1f;
        }

        // Scale the model to fit the target size
        float scaleFactor = targetSize / maxDimension;
        model.localScale = Vector3.one * scaleFactor;

        // Recalculate bounds after scaling
        bound = CalculateBounds(model);

        // Position the model so its bottom is at the pivot point
        bottomPoint = bound.center - new Vector3(0, bound.extents.y, 0);
        model.position = -bottomPoint;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="aObjects"></param>
    /// <returns></returns>
    public static Bounds CalculateBounds(params Transform[] aObjects)
    {
        Bounds b = new Bounds();
        foreach (var o in aObjects)
        {
            var renderers = new List<Renderer>();
            renderers.AddRange(o.GetComponentsInChildren<MeshRenderer>());
            renderers.AddRange(o.GetComponentsInChildren<SkinnedMeshRenderer>());

            foreach (var r in renderers)
            {
                if (r.GetComponent<ParticleSystem>() != null) continue;

                if (b.size == Vector3.zero)
                    b = r.bounds;
                else
                    b.Encapsulate(r.bounds);
            }

            /* var colliders = o.GetComponentsInChildren<Collider>();
             foreach (var c in colliders)
             {
                 if (b.size == Vector3.zero)
                     b = c.bounds;
                 else
                     b.Encapsulate(c.bounds);
             }*/
        }

        return b;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(bottomPoint, 0.05f);

        /* if (model != null)
         {
             var bounds = CalculateBounds(model);
             Gizmos.DrawWireCube(bounds.center, bounds.size);
         }*/
    }
}
#if UNITY_EDITOR
[CustomEditor(typeof(CalibrationScene))]
public class CalibrationSceneEditor : Editor
{
    public CalibrationScene script;

    private void OnEnable()
    {
        script = (CalibrationScene)target;
    }

    public override void OnInspectorGUI()
    {

        DragArea();
        GUILayout.Space(4);
        base.OnInspectorGUI();
        GUILayout.Space(2);

        if (GUILayout.Button("Calculate Pivot"))
        {
            script.CenterModel();
        }
        
        GUILayout.Space(10);
        EditorGUILayout.LabelField("Camera Positions", EditorStyles.boldLabel);
        
        if (script.sceneCamera != null)
        {
            if (GUILayout.Button("Add Current Camera Position"))
            {
                AddCurrentCameraPosition();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("Assign a Scene Camera to use camera position features.", MessageType.Info);
        }
    }

    /// <summary>
    /// Adds the current camera position and rotation to the list
    /// </summary>
    private void AddCurrentCameraPosition()
    {
        if (script.sceneCamera == null) return;

        string posName = "Position " + (script.CameraPositionCount + 1);
        script.AddCameraPosition(
            posName,
            script.sceneCamera.transform.position,
            script.sceneCamera.transform.rotation
        );
        
        EditorUtility.SetDirty(script);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="drop"></param>
    void CheckDrop(GameObject drop)
    {
        if (drop == null) return;

        // check if the gameobject is a prefab
        bool isPrefab = PrefabUtility.IsPartOfAnyPrefab(drop);

        // check if the gameobject is a prefab instance
        bool isPrefabInstance = PrefabUtility.IsPartOfPrefabInstance(drop);

        if (!isPrefab || isPrefabInstance)
        {
            script.SetModel(drop);
            script.CenterModel();
            return;
        }

        var instance = PrefabUtility.InstantiatePrefab(drop) as GameObject;
        script.SetModel(instance);
        script.CenterModel();
    }

    /// <summary>
    /// 
    /// </summary>
    void DragArea()
    {
        Event evt = Event.current;
        Rect drop_area = GUILayoutUtility.GetRect(0.0f, 100, GUILayout.ExpandWidth(true));

        var center = drop_area;
        center.y += (center.height * 0.5f) - 10;
        center.height = 20;
        GUI.Box(drop_area, GUIContent.none);
        GUI.Label(center, "Drag & Drop model here", EditorStyles.centeredGreyMiniLabel);

        switch (evt.type)
        {
            case EventType.DragUpdated:
            case EventType.DragPerform:
                if (!drop_area.Contains(evt.mousePosition))
                    break;

                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

                if (evt.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();

                    foreach (var dragged_object in DragAndDrop.objectReferences)
                    {
                        // Do something with the prefab here
                        GameObject prefab = dragged_object as GameObject;
                        CheckDrop(prefab);
                    }
                }

                Event.current.Use();
                break;
        }
    }
}
#endif