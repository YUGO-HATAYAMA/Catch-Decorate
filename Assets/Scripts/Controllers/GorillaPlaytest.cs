#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEditor;

namespace CatchAndDecorate
{
    // Arena playtest entry point, never included in a player build or saved in a scene.
    public sealed class GorillaPlaytest : MonoBehaviour
    {
        const string Prefab = "Assets/Prefab/BlueMoldGorilla/BlueMoldGorilla.prefab";
        ThirdPersonController player;
        PlayerHealthController health;
        GameObject gorilla;
        bool small;
        string SelectedPrefab => small ? "Assets/Prefab/SporeSpinner/SporeSpinner.prefab" : Prefab;
        Pose lobby, entry;
        float radius;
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
            bool mini = Keyboard.current?.gKey.wasPressedThisFrame == true ||
                Gamepad.current?.dpad.up.wasPressedThisFrame == true;
            if (!mini && Keyboard.current?.hKey.wasPressedThisFrame != true &&
                Gamepad.current?.dpad.down.wasPressedThisFrame != true) return;
            if (gorilla) Leave();
            else { small = mini; Enter(); }
        }

        void Enter()
        {
            var wall = GetComponentInChildren<MeshCollider>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SelectedPrefab);
            var ray = new Ray(transform.position + Vector3.up * .5f, Vector3.forward);
            if (!prefab || (small ? !prefab.GetComponent<SporeSpinnerController>() : !prefab.GetComponent<GorillaArenaController>()) || !wall ||
                !wall.Raycast(ray, out var hit, 50))
            {
                Debug.LogError("ゴリラのPrefabまたはアリーナの外壁を確認できません。", this);
                return;
            }
            radius = hit.distance;
            player.Respawn(entry);
            if (health) health.SetCheckpoint(entry);
            Spawn(prefab);
        }

        void Spawn(GameObject prefab)
        {
            var boss = Instantiate(prefab, transform.position + Vector3.forward * 7, Quaternion.Euler(0, 180, 0));
            gorilla = boss;
            if (small) boss.GetComponent<SporeSpinnerController>().Begin(player.transform, transform.position, radius);
            else boss.GetComponent<GorillaArenaController>().Begin(player.transform, transform.position, radius);
        }

        void OnResume(bool restart)
        {
            if (!gorilla) return;
            Destroy(gorilla);
            if (restart)
            {
                player.Respawn(lobby);
            }
            else Spawn(AssetDatabase.LoadAssetAtPath<GameObject>(SelectedPrefab));
        }

        void Leave()
        {
            Destroy(gorilla);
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
