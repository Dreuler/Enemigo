using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Configura una camara Cinemachine que sigue al jugador (objeto con tag "Player").
// Se ejecuta sola cuando la escena abierta no tiene camara Cinemachine,
// y tambien desde el menu: Tools > Configurar Camara Cinemachine.
[InitializeOnLoad]
public static class CinemachineSetup
{
    private const string NombreCamara = "CM Camara Jugador";

    static CinemachineSetup()
    {
        EditorApplication.delayCall += AutoConfigurar;
    }

    private static void AutoConfigurar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Object.FindAnyObjectByType<CinemachineCamera>() != null) return;
        if (GameObject.FindGameObjectWithTag("Player") == null) return;

        Configurar();
    }

    [MenuItem("Tools/Configurar Camara Cinemachine")]
    public static void Configurar()
    {
        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (jugador == null)
        {
            Debug.LogError("No hay ningun objeto con el tag 'Player' en la escena.");
            return;
        }

        // 1. Main Camera: se saca de dentro del jugador y se le pone el CinemachineBrain
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(go, "Crear Main Camera");
        }
        if (cam.transform.parent != null)
            Undo.SetTransformParent(cam.transform, null, "Sacar Main Camera del jugador");
        if (cam.GetComponent<CinemachineBrain>() == null)
            Undo.AddComponent<CinemachineBrain>(cam.gameObject);

        // 2. Camara virtual que sigue al jugador
        CinemachineCamera vcam = Object.FindAnyObjectByType<CinemachineCamera>();
        if (vcam == null)
        {
            var go = new GameObject(NombreCamara);
            Undo.RegisterCreatedObjectUndo(go, "Crear camara Cinemachine");
            vcam = go.AddComponent<CinemachineCamera>();
        }

        vcam.Follow = jugador.transform;
        vcam.LookAt = jugador.transform;
        vcam.Lens.FieldOfView = 60f;

        // Cuerpo: seguir desde atras y arriba, con suavidad
        var follow = vcam.GetComponent<CinemachineFollow>();
        if (follow == null) follow = vcam.gameObject.AddComponent<CinemachineFollow>();
        follow.FollowOffset = new Vector3(0f, 6f, -9f);
        follow.TrackerSettings.BindingMode = BindingMode.WorldSpace;
        follow.TrackerSettings.PositionDamping = new Vector3(0.6f, 0.6f, 0.6f);

        // Apuntado: mirar siempre al jugador
        var composer = vcam.GetComponent<CinemachineRotationComposer>();
        if (composer == null) composer = vcam.gameObject.AddComponent<CinemachineRotationComposer>();
        composer.TargetOffset = new Vector3(0f, 1f, 0f);
        composer.Damping = new Vector2(0.5f, 0.5f);

        vcam.transform.position = jugador.transform.position + follow.FollowOffset;
        vcam.transform.LookAt(jugador.transform.position + Vector3.up);

        EditorUtility.SetDirty(vcam.gameObject);
        EditorSceneManager.MarkSceneDirty(vcam.gameObject.scene);
        Selection.activeGameObject = vcam.gameObject;
        Debug.Log("Camara Cinemachine configurada siguiendo a '" + jugador.name + "'. Guarda la escena (Ctrl+S).");
    }
}
