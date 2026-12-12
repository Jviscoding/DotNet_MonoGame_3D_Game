// --------------------------------------------------------------------------------------------------------------------
// <copyright company="Photon Engine">Photon Engine 2026</copyright>
// <summary>Shows how to use the Photon features with minimal "game" code.</summary>
// <author>developer@photonengine.com</author>
// --------------------------------------------------------------------------------------------------------------------

using System.Collections.Concurrent;
using System.Text;
using DemoParticle;
using Photon.Realtime;
using Spectre.Console;
using Spectre.Console.Rendering;


// this section captures the console output and makes sure it goes into the right hand panel
var realStdout = Console.Out;
var realStderr = Console.Error;

var logBuffer = new ConcurrentQueue<string>();

const int logBufferCap = 500;
const int logViewportLines = 30;
const int renderIntervalMs = 50;

var captureWriter = new LineCaptureWriter(line =>
{
    logBuffer.Enqueue(line);
    while (logBuffer.Count > logBufferCap && logBuffer.TryDequeue(out _)) { }
});

Console.SetOut(captureWriter);
Console.SetError(captureWriter);

// console and panel setup
var ansi = AnsiConsole.Create(new AnsiConsoleSettings
{
    Out = new AnsiConsoleOutput(realStdout),
});

var layout = new Layout("root").SplitColumns(
    new Layout("left"),
    new Layout("right"));

layout["left"].Update(new Panel(new Markup("[grey]Connecting...[/]")).Header("Particles").Expand());
layout["right"].Update(new Panel(BuildLogRows()).Header("Console").Expand());



// this is where the actual Photon Realtime code starts

var appSettings = new AppSettings
{
    AppIdRealtime = "<your appid>",
    AppVersion = "1.0",
    FixedRegion = "eu",
};


// creating the RealtimeClient, connecting, matchmaking and all that is handled in the GameLogic class
var gameLogic = new GameLogic();
gameLogic.CallConnect(appSettings);


try
{
    ansi.Live(layout).Start(ctx =>
    {
        Canvas? canvas = null;
        int canvasGridSize = 0;
        int lastRender = Environment.TickCount;

        // this is the main loop / game loop
        while (true)
        {
            if (Console.KeyAvailable && Console.ReadKey(intercept: true).Key == ConsoleKey.Escape)
            {
                break;
            }
            Thread.Sleep(1);
            
            
            // again, the main update loop for the RealtimeClient is handled in the GameLogic class
            // here, we just make sure it is called frequently (practically the game loop)
            gameLogic.UpdateLoop();


            // below is only code to update the visuals which is only done in intervals (this is just a console sample after all)
            if (Environment.TickCount - lastRender < renderIntervalMs)
            {
                continue;
            }


            // this renders the left panel, if in room (showing the player positions)
            if (gameLogic.RealtimeClient.InRoom)
            {
                int gridSize = gameLogic.GridSize;
                if (canvas == null || canvasGridSize != gridSize)
                {
                    canvas = new Canvas(gridSize, gridSize);
                    canvasGridSize = gridSize;
                    layout["left"].Size(gridSize * 2 + 4);
                }

                for (int y = 0; y < gridSize; y++)
                {
                    for (int x = 0; x < gridSize; x++)
                    {
                        canvas.SetPixel(x, y, Color.Grey15);
                    }
                }

                Color panelColor = Color.White;
                foreach (var p in gameLogic.ParticlePlayers.Values)
                {
                    if (p.PosX < 0 || p.PosX >= gridSize || p.PosY < 0 || p.PosY >= gridSize)
                    {
                        continue;
                    }
                    byte r = (byte)((p.Color >> 16) & 0xFF);
                    byte g = (byte)((p.Color >> 8) & 0xFF);
                    byte b = (byte)(p.Color & 0xFF);
                    Color c = new Color(r, g, b);
                    canvas.SetPixel(p.PosX, p.PosY, c);

                    if (p.IsLocal) 
                    {
                        panelColor = c;
                    }
                }

                var leftPanel = new Panel(Align.Center(canvas, VerticalAlignment.Middle))
                               .Header("Particles")
                               .Expand();
                if (gameLogic.LocalPlayer != null)
                {
                    leftPanel.BorderColor(panelColor);
                }
                layout["left"].Update(leftPanel);
            }

            layout["right"].Update(new Panel(BuildLogRows()).Header("Console").Expand());

            ctx.Refresh();
            lastRender = Environment.TickCount;
        }

        // when the app closes, we want to disconnect. 
        gameLogic.RealtimeClient.Disconnect();
        // to get the local callbacks of the disconnect, continue to call RealtimeClient.Service() - done in UpdateLoop()
        gameLogic.UpdateLoop();
    });
}
finally
{
    Console.SetOut(realStdout);
    Console.SetError(realStderr);
}


IRenderable BuildLogRows()
{
    var snapshot = logBuffer.ToArray();
    var start = Math.Max(0, snapshot.Length - logViewportLines);
    var rows = new List<IRenderable>(snapshot.Length - start);
    for (int i = start; i < snapshot.Length; i++)
    {
        rows.Add(new Markup(Markup.Escape(snapshot[i])));
    }
    if (rows.Count == 0)
    {
        rows.Add(new Markup("[grey](no output yet)[/]"));
    }
    return new Rows(rows);
}


// TextWriter to write captured console output to
internal sealed class LineCaptureWriter : System.IO.TextWriter
{
    private readonly Action<string> onLine;
    private readonly StringBuilder pending = new();
    private readonly object gate = new();

    public LineCaptureWriter(Action<string> onLine)
    {
        this.onLine = onLine;
    }

    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value)
    {
        lock (gate)
        {
            if (value == '\n')
            {
                onLine(pending.ToString());
                pending.Clear();
            }
            else if (value != '\r')
            {
                pending.Append(value);
            }
        }
    }

    public override void Write(string? value)
    {
        if (value == null) return;
        lock (gate)
        {
            foreach (var ch in value)
            {
                if (ch == '\n')
                {
                    onLine(pending.ToString());
                    pending.Clear();
                }
                else if (ch != '\r')
                {
                    pending.Append(ch);
                }
            }
        }
    }
}
