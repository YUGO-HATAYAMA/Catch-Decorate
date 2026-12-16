#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEditor;

namespace CatchAndDecorate
{
    // Temporary playtest entry point, never included in a player build or saved in a scene.
    public sealed class GorillaPlaytest : MonoBehaviour
    {
        const string Prefab = "Assets/Prefab/BlueMoldGorilla/BlueMoldGorilla.prefab";
        ThirdPersonController player;
        PlayerHealthController health;
        GorillaArenaController gorilla;
        Pose lobby, entry;
        float radius;
        Vector3 savedCamera;

        // Override only the live play-mode instance. Keep the lobby settings and scene file intact.
        void SetArenaCamera(bool active)
        {
            using var settings = new SerializedObject(player);
            var pitch = settings.FindProperty("initialPitch");
            var distance = settings.FindProperty("distance");
            var height = settings.FindProperty("pivotHeight");
            if (active) savedCamera = new Vector3(pitch.floatValue, distance.floatValue, height.floatValue);
            pitch.floatValue = active ? 6f : savedCamera.x;
            distance.floatValue = active ? 5.6f : savedCamera.y;
            height.floatValue = active ? 1.75f : savedCamera.z;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (SceneManager.GetActiveScene().name != "SweetsKingdom") return;
            var arena = GameObject.Find("CrownArena");
            var player = FindAnyObjectByType<ThirdPersonController>();
            if (!arena || !player || arena.GetComponent<GorillaPlaytest>()) return;
            var trial = arena.AddComponent<GorillaPlaytest>();
            trial.player = player;
            trial.health = player.GetComponent<PlayerHealthController>();
            trial.lobby = new Pose(player.transform.position, player.transform.rotation);
            trial.entry = new Pose(arena.transform.position + new Vector3(0, .06f, -10), Quaternion.identity);
            if (trial.health) trial.health.Resumed += trial.OnResume;
        }

        void Update()
        {
            if (!player || !Application.isFocused || (health && health.Locked)) return;
            if (Keyboard.current?.gKey.wasPressedThisFrame != true &&
                Gamepad.current?.dpad.up.wasPressedThisFrame != true) return;
            if (gorilla) Leave();
            else Enter();
        }

        void Enter()
        {
            var wall = GetComponentInChildren<MeshCollider>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            var ray = new Ray(transform.position + Vector3.up * .5f, Vector3.forward);
            if (!prefab || !prefab.GetComponent<GorillaArenaController>() || !wall ||
                !wall.Raycast(ray, out var hit, 50))
            {
                Debug.LogError("ゴリラのPrefabまたはアリーナの外壁を確認できません。", this);
                return;
            }
            radius = hit.distance;
            SetArenaCamera(true);
            player.Respawn(entry);
            if (health) health.SetCheckpoint(entry);
            Spawn(prefab);
        }

        void Spawn(GameObject prefab)
        {
            var boss = Instantiate(prefab, transform.position + Vector3.forward * 7, Quaternion.Euler(0, 180, 0));
            gorilla = boss.GetComponent<GorillaArenaController>();
            gorilla.Begin(player.transform, transform.position, radius);
        }

        void OnResume(bool restart)
        {
            if (!gorilla) return;
            Destroy(gorilla.gameObject);
            if (restart)
            {
                SetArenaCamera(false);
                player.Respawn(lobby);
            }
            else Spawn(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        }

        void Leave()
        {
            Destroy(gorilla.gameObject);
            SetArenaCamera(false);
            player.Respawn(lobby);
            if (health) health.SetCheckpoint(lobby);
        }

        void OnDestroy()
        {
            if (health) health.Resumed -= OnResume;
        }
    }
}
#endif
