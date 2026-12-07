using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// File-driven editor autopilot: lets an external agent drive play mode and
// read game state without touching the mouse or stealing window focus.
//
// Write one command per line to Temp/autopilot.cmd; results go to Temp/autopilot.out.
//   play            enter play mode
//   stop            leave play mode
//   dump            append player state (position, velocity, grounded)
//   shot <name>     render the main camera to Temp/<name>.png
//   move <x> <frames>  push the player rigidbody horizontally for N frames
//   jump            apply a jump impulse to the player rigidbody
[InitializeOnLoad]
public static class AutoPilot
{
    // Where commands are read from and results are written to, plus its timers.
    private const string CmdPath = "Temp/autopilot.cmd";
    private const string OutPath = "Temp/autopilot.out";

    private static DateTime lastWrite = DateTime.MinValue;
    private static float forceX;
    private static int forceFrames;
    private static double lastTrace;

    // Runs when the editor loads: check for commands every editor update.
    static AutoPilot()
    {
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/AutoPilot Status")]
    // Menu item: prints whether AutoPilot is running.
    private static void Status()
    {
        Debug.Log($"AutoPilot active. playMode={EditorApplication.isPlaying}");
    }

    // Every editor update: keep pushing the player if asked, and run any new commands from the command file.
    private static void Tick()
    {
        if (forceFrames > 0)
        {
            ApplyForce();
        }

        TracePlaying();

        if (!File.Exists(CmdPath))
        {
            return;
        }

        DateTime write = File.GetLastWriteTimeUtc(CmdPath);
        if (write == lastWrite)
        {
            return;
        }

        lastWrite = write;
        string[] lines;
        try
        {
            lines = File.ReadAllLines(CmdPath);
        }
        catch (IOException)
        {
            return;
        }

        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }
            Run(line);
        }
    }

    // While play mode runs, record the player's position once a second so a
    // human play test leaves behind evidence an agent can read afterwards.
    // While playing, writes the player's state to the results file now and then.
    private static void TracePlaying()
    {
        if (!EditorApplication.isPlaying)
        {
            return;
        }

        double now = EditorApplication.timeSinceStartup;
        if (now - lastTrace < 1.0)
        {
            return;
        }

        lastTrace = now;
        string state = DumpPlayer();
        try
        {
            File.AppendAllText(
                "Temp/autopilot.trace",
                $"{DateTime.Now:HH:mm:ss.fff} {state}{Environment.NewLine}",
                Encoding.UTF8);
        }
        catch (IOException)
        {
        }
    }

    // Runs one command line (play, stop, dump, shot, move, jump).
    private static void Run(string line)
    {
        string[] parts = line.Split(' ');
        string verb = parts[0].ToLowerInvariant();

        switch (verb)
        {
            case "play":
                EditorApplication.EnterPlaymode();
                Emit("play requested");
                break;

            case "stop":
                EditorApplication.ExitPlaymode();
                Emit("stop requested");
                break;

            case "dump":
                Emit(DumpPlayer());
                break;

            case "shot":
                Emit(TakeShot(parts.Length > 1 ? parts[1] : "shot"));
                break;

            case "move":
                if (parts.Length >= 3)
                {
                    forceX = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    forceFrames = int.Parse(parts[2]);
                    Emit($"move x={forceX} frames={forceFrames}");
                }
                break;

            case "jump":
                Emit(DoJump());
                break;

            default:
                Emit($"unknown command: {line}");
                break;
        }
    }

    // Finds the player in the scene.
    private static GameObject Player()
    {
        GameObject go = GameObject.Find("EINB");
        if (go != null)
        {
            return go;
        }
        return GameObject.FindWithTag("Player");
    }

    // Describes the player's position, speed and ground state as text.
    private static string DumpPlayer()
    {
        GameObject go = Player();
        if (go == null)
        {
            return "player=missing";
        }

        Transform t = go.transform;
        Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
        string vel = rb != null ? rb.velocity.ToString("F3") : "no-rb";
        string body = rb != null ? rb.bodyType.ToString() : "no-rb";
        var controller = go.GetComponent<PlayerController>();
        string grounded = controller != null ? controller.IsGrounded.ToString() : "no-controller";
        return $"player=ok name={go.name} active={go.activeInHierarchy} pos={t.position.ToString("F3")} vel={vel} body={body} grounded={grounded} playing={EditorApplication.isPlaying} frame={Time.frameCount}";
    }

    // Makes the player jump.
    private static string DoJump()
    {
        GameObject go = Player();
        if (go == null)
        {
            return "jump: player=missing";
        }
        Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            return "jump: no rigidbody";
        }
        rb.velocity = new Vector2(rb.velocity.x, 8f);
        return $"jump: applied vel={rb.velocity.ToString("F3")}";
    }

    // Pushes the player sideways for the requested number of frames.
    private static void ApplyForce()
    {
        GameObject go = Player();
        if (go == null)
        {
            forceFrames = 0;
            return;
        }
        Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            forceFrames = 0;
            return;
        }
        rb.velocity = new Vector2(forceX, rb.velocity.y);
        forceFrames--;
    }

    // Saves a picture of what the main camera sees.
    private static string TakeShot(string name)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return "shot: no main camera";
        }

        const int width = 1280;
        const int height = 720;
        var rt = new RenderTexture(width, height, 24);
        RenderTexture previous = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;

        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();

        cam.targetTexture = null;
        RenderTexture.active = previous;
        rt.Release();

        string path = $"Temp/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        return $"shot: {path} at {cam.transform.position.ToString("F2")}";
    }

    // Writes a message to the results file.
    private static void Emit(string message)
    {
        try
        {
            File.AppendAllText(
                OutPath,
                $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}",
                Encoding.UTF8);
        }
        catch (IOException)
        {
            // Editor busy writing; the next command will retry.
        }
    }
}
