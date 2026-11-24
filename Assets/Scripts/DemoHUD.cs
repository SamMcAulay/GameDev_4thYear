using UnityEngine;

// On-screen controls and a crosshair for throwing sponges.
public class DemoHUD : MonoBehaviour
{
    const string Help =
        "WASD move   Shift run   Space jump   Mouse look\n" +
        "E wave   F toggle cleaning\n" +
        "Left click throw sponge   R get up";

    void OnGUI()
    {
        int size = Mathf.Max(12, Screen.height / 40); // readable in a small Game view and full screen
        var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold };
        var box = new Rect(size, size, Screen.width - size * 2, size * 6);
        GUI.color = Color.black;
        GUI.Label(new Rect(box.x + 2, box.y + 2, box.width, box.height), Help, style);
        GUI.color = Color.white;
        GUI.Label(box, Help, style);
        GUI.Label(new Rect(Screen.width / 2f - size / 3f, Screen.height / 2f - size * 0.7f, size * 2, size * 2), "+", style);
    }
}
