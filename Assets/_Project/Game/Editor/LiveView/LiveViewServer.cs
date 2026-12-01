using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>
    /// Live view for the user and Claude: an HTTP server inside the Editor (http://localhost:8787).
    /// The page (LiveView/web) streams frames rendered by <see cref="LiveViewRender"/>, lets you fly around,
    /// pick objects (<see cref="LiveViewPick"/>) and leave marks (<see cref="LiveViewMarks"/>, LiveView/marks.json).
    /// Requests are taken on a listener thread and handled on the main thread (EditorApplication.update).
    /// Off with the env var HNS_LIVEVIEW=0 (batch mode never starts it).
    /// </summary>
    [InitializeOnLoad]
    public static class LiveViewServer
    {
        public const int Port = 8787;
        static HttpListener _listener;
        static readonly ConcurrentQueue<HttpListenerContext> Queue = new ConcurrentQueue<HttpListenerContext>();
        public static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "LiveView"));
        public static double LastRequest;

        static LiveViewServer()
        {
            if (Application.isBatchMode || Environment.GetEnvironmentVariable("HNS_LIVEVIEW") == "0") return;
            _hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
            Start();
        }

        // The editor sleeps in the background (no focus) and only wakes up on window messages:
        // the listener thread and a 150 ms timer post WM_NULL while there is work or someone is watching.
        static IntPtr _hwnd;
        static System.Threading.Timer _waker;
        public static volatile bool WantTick = true;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        static long _lastRequestTicks;
        static bool _inited;

        public static void Wake()
        {
            if (_hwnd != IntPtr.Zero) PostMessage(_hwnd, 0, IntPtr.Zero, IntPtr.Zero);
        }

        static void Start()
        {
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://localhost:{Port}/");
                _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
                _listener.Start();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LiveView] port {Port} unavailable: {e.Message}");
                _listener = null;
                return;
            }
            _listener.BeginGetContext(OnContext, _listener);
            EditorApplication.update += Pump;
            _waker = new System.Threading.Timer(_ =>
            {
                if (_hwnd == IntPtr.Zero) return;
                bool recent = DateTime.UtcNow.Ticks - System.Threading.Interlocked.Read(ref _lastRequestTicks) < TimeSpan.TicksPerSecond * 3;
                if (WantTick || recent || !Queue.IsEmpty) Wake();
            }, null, 150, 150);
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            Debug.Log($"[LiveView] http://localhost:{Port}");
        }

        static void Stop()
        {
            EditorApplication.update -= Pump;
            _waker?.Dispose();
            _waker = null;
            var l = _listener;
            _listener = null;
            try { l?.Close(); } catch { }
            while (Queue.TryDequeue(out var c)) { try { c.Response.Abort(); } catch { } }
            LiveViewRender.Dispose();
        }

        static void OnContext(IAsyncResult ar)
        {
            var l = (HttpListener)ar.AsyncState;
            HttpListenerContext ctx = null;
            try { ctx = l.EndGetContext(ar); } catch { }
            if (ctx != null)
            {
                Queue.Enqueue(ctx);
                System.Threading.Interlocked.Exchange(ref _lastRequestTicks, DateTime.UtcNow.Ticks);
                Wake();
            }
            try { if (l.IsListening) l.BeginGetContext(OnContext, l); } catch { }
        }

        static void Pump()
        {
            if (_hwnd == IntPtr.Zero) _hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
            if (!_inited)
            {
                _inited = true;
                WantTick = false;
                try { LiveViewTargets.Init(); } catch (Exception e) { Debug.LogException(e); }
            }
            LiveViewTargets.Tick();
            int n = 0;
            while (n++ < 16 && Queue.TryDequeue(out var ctx))
            {
                LastRequest = EditorApplication.timeSinceStartup;
                try { LiveViewRoutes.Handle(ctx); }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    try { Send(ctx, 500, "text/plain", Encoding.UTF8.GetBytes(e.ToString())); } catch { }
                }
            }
        }

        public static void Send(HttpListenerContext ctx, int code, string type, byte[] body)
        {
            var r = ctx.Response;
            r.StatusCode = code;
            r.ContentType = type;
            r.Headers["Cache-Control"] = "no-store";
            r.Headers["Access-Control-Allow-Origin"] = "*";
            r.ContentLength64 = body.Length;
            r.OutputStream.Write(body, 0, body.Length);
            r.OutputStream.Close();
        }

        public static void Json(HttpListenerContext ctx, string json) =>
            Send(ctx, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));

        public static string Body(HttpListenerContext ctx)
        {
            using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8)) return sr.ReadToEnd();
        }
    }
}
