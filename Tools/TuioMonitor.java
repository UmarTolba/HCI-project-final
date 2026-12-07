import TUIO.*;
import com.illposed.osc.OSCMessage;
import com.illposed.osc.OSCPortOut;
import java.io.File;
import java.io.IOException;
import java.net.InetAddress;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Java counterpart of Assets/Person1_Museum/Scripts/Input/TuioUdpReceiver.cs.
 *
 * Listens for TUIO 1.1 /tuio/2Dobj messages (default UDP port 3333, same as the
 * Unity receiver) using the TUIO11_JAVA library, and prints the same object
 * state the Unity radial pie menu consumes: sessionId, symbolId, normalized
 * x/y, angle and velocities.
 *
 * Before listening it checks whether reacTIVision is installed, on both macOS
 * and Windows, so a teammate on either platform gets a clear message.
 *
 * NOTE: only ONE process can bind UDP port 3333 at a time. Stop the Unity
 * museum app (or run this on another machine) before running this monitor.
 *
 * Build & run (from the project root):
 *   javac -cp TUIO11_JAVA/libTUIO.jar -d Tools Tools/TuioMonitor.java
 *   java  -cp "Tools:TUIO11_JAVA/libTUIO.jar" TuioMonitor [port]
 */
public class TuioMonitor implements TuioListener {

    private static final long STALE_TIMEOUT_MS = 750; // matches staleTimeoutSeconds in TuioUdpReceiver.cs
    private final int targetSymbolId; // -1 accepts any TUIO marker
    private final OSCPortOut forwardOut; // null = no forwarding
    private long forwardFrame = 0;

    private final Map<Long, TuioObject> objects = new HashMap<Long, TuioObject>();
    private long lastPacketMs = 0;

    public TuioMonitor(int targetSymbolId) {
        this(targetSymbolId, null);
    }

    public TuioMonitor(int targetSymbolId, OSCPortOut forwardOut) {
        this.targetSymbolId = targetSymbolId;
        this.forwardOut = forwardOut;
    }

    // ---------- reacTIVision installation check ----------

    private static List<String> reacTIVisionCandidates() {
        List<String> paths = new ArrayList<String>();
        String os = System.getProperty("os.name", "").toLowerCase();

        if (os.contains("win")) {
            String pf = System.getenv("ProgramFiles");
            String pfx86 = System.getenv("ProgramFiles(x86)");
            String local = System.getenv("LOCALAPPDATA");
            if (pf != null) {
                paths.add(pf + "\\reacTIVision\\reacTIVision.exe");
                paths.add(pf + "\\reacTIVision-1.5.1\\reacTIVision.exe");
            }
            if (pfx86 != null) {
                paths.add(pfx86 + "\\reacTIVision\\reacTIVision.exe");
                paths.add(pfx86 + "\\reacTIVision-1.5.1\\reacTIVision.exe");
            }
            if (local != null)
                paths.add(local + "\\Programs\\reacTIVision\\reacTIVision.exe");
            paths.add("C:\\reacTIVision\\reacTIVision.exe");
        } else {
            // macOS (also covers Linux layouts)
            String home = System.getProperty("user.home");
            paths.add("/Applications/reacTIVision/reacTIVision.app");
            paths.add("/Applications/reacTIVision.app");
            paths.add(home + "/Applications/reacTIVision/reacTIVision.app");
            paths.add(home + "/Applications/reacTIVision.app");
        }
        return paths;
    }

    private static boolean findReacTIVision(StringBuilder found) {
        // Versioned folder names like reacTIVision-1.5.1-mac64 also count.
        File appDir = new File("/Applications");
        File[] entries = appDir.listFiles();
        if (entries != null) {
            for (File f : entries) {
                if (f.isDirectory() && f.getName().toLowerCase().startsWith("reactivision")
                        && new File(f, "reacTIVision.app").isDirectory()) {
                    found.append(f.getAbsolutePath()).append("/reacTIVision.app");
                    return true;
                }
            }
        }
        for (String p : reacTIVisionCandidates()) {
            if (new File(p).exists()) {
                found.append(p);
                return true;
            }
        }
        return false;
    }

    // ---------- TUIO listener callbacks ----------

    public void addTuioObject(TuioObject tobj) {
        objects.put(tobj.getSessionID(), tobj);
        lastPacketMs = System.currentTimeMillis();
        printState("ADD", tobj);
    }

    public void updateTuioObject(TuioObject tobj) {
        objects.put(tobj.getSessionID(), tobj);
        lastPacketMs = System.currentTimeMillis();
        printState("SET", tobj);
    }

    public void removeTuioObject(TuioObject tobj) {
        objects.remove(tobj.getSessionID());
        lastPacketMs = System.currentTimeMillis();
        System.out.println("DEL obj symbolId=" + tobj.getSymbolID()
                + " sessionId=" + tobj.getSessionID());
    }

    public void addTuioCursor(TuioCursor tcur) {
        lastPacketMs = System.currentTimeMillis();
    }

    public void updateTuioCursor(TuioCursor tcur) {
        lastPacketMs = System.currentTimeMillis();
    }

    public void removeTuioCursor(TuioCursor tcur) {
        lastPacketMs = System.currentTimeMillis();
    }

    public void addTuioBlob(TuioBlob tblb) {
        lastPacketMs = System.currentTimeMillis();
    }

    public void updateTuioBlob(TuioBlob tblb) {
        lastPacketMs = System.currentTimeMillis();
    }

    public void removeTuioBlob(TuioBlob tblb) {
        lastPacketMs = System.currentTimeMillis();
    }

    public void refresh(TuioTime frameTime) {
        // Drop objects that stopped being reported, like the stale check in Unity.
        long now = System.currentTimeMillis();
        if (lastPacketMs > 0 && now - lastPacketMs > STALE_TIMEOUT_MS && !objects.isEmpty()) {
            objects.clear();
            System.out.println("STALE: no TUIO packets for " + STALE_TIMEOUT_MS + "ms, objects cleared");
        }
        if (forwardOut != null)
            forwardBundle();
    }

    /**
     * Re-emits the current object state as a fresh /tuio/2Dobj bundle to Unity.
     * This is how Java sits between reacTIVision (port 3333) and Unity
     * (listenPort changed to the forward port, e.g. 3334): reacTIVision keeps
     * sending to 3333, Java receives there and forwards to Unity's port.
     */
    private void forwardBundle() {
        try {
            for (TuioObject tobj : objects.values()) {
                Object[] setArgs = { "set", (int) tobj.getSessionID(), tobj.getSymbolID(),
                        tobj.getX(), tobj.getY(), tobj.getAngle(),
                        tobj.getXSpeed(), tobj.getYSpeed(), tobj.getRotationSpeed(),
                        tobj.getMotionAccel(), tobj.getRotationAccel() };
                forwardOut.send(new OSCMessage("/tuio/2Dobj", setArgs));
            }

            Object[] fseqArgs = { "fseq", (int) ++forwardFrame };
            forwardOut.send(new OSCMessage("/tuio/2Dobj", fseqArgs));

            Object[] aliveArgs = new Object[objects.size() + 1];
            aliveArgs[0] = "alive";
            int i = 1;
            for (Long id : objects.keySet())
                aliveArgs[i++] = id.intValue();
            forwardOut.send(new OSCMessage("/tuio/2Dobj", aliveArgs));
        } catch (IOException e) {
            System.out.println("Forward to Unity failed: " + e.getMessage());
        }
    }

    private void printState(String op, TuioObject tobj) {
        if (targetSymbolId >= 0 && tobj.getSymbolID() != targetSymbolId)
            return;
        System.out.printf("%s obj symbolId=%d sessionId=%d x=%.4f y=%.4f angle=%.4f vx=%.4f vy=%.4f va=%.4f%n",
                op, tobj.getSymbolID(), tobj.getSessionID(),
                tobj.getX(), tobj.getY(), tobj.getAngle(),
                tobj.getXSpeed(), tobj.getYSpeed(), tobj.getRotationSpeed());
    }

    // ---------- TUIO sender (simulator mode) ----------

    /**
     * Sends simulated /tuio/2Dobj traffic to the Unity receiver so both can run
     * at the same time: Unity binds UDP 3333, this only sends datagrams.
     * Marker 7 traces a circle; move/rotate it with --radius/--speed if needed.
     */
    private static void runSender(int port, int symbolId, double radius, double speedRadPerSec)
            throws IOException, InterruptedException {
        OSCPortOut out = new OSCPortOut(InetAddress.getByName("127.0.0.1"), port);
        long sessionId = 1;
        long frame = 0;
        double angle = 0;
        System.out.println("Sending simulated TUIO object (symbolId=" + symbolId
                + ") to 127.0.0.1:" + port + " at ~30fps. Ctrl+C to quit.");

        while (true) {
            float x = (float) (0.5 + radius * Math.cos(angle));
            float y = (float) (0.5 + radius * Math.sin(angle));
            float a = (float) angle;

            Object[] setArgs = { "set", (int) sessionId, symbolId,
                    x, y, a, 0f, 0f, 0f, 0f, 0f };
            out.send(new OSCMessage("/tuio/2Dobj", setArgs));

            Object[] fseqArgs = { "fseq", (int) ++frame };
            out.send(new OSCMessage("/tuio/2Dobj", fseqArgs));

            Object[] aliveArgs = { "alive", (int) sessionId };
            out.send(new OSCMessage("/tuio/2Dobj", aliveArgs));

            angle += speedRadPerSec * 0.033;
            Thread.sleep(33);
        }
    }

    // ---------- entry point ----------

    public static void main(String[] argv) {
        int port = 3333;
        int targetSymbolId = -1;
        int forwardPort = -1;
        boolean sendMode = false;
        double radius = 0.25;
        double speed = 1.5;

        for (String arg : argv) {
            try {
                if (arg.equals("--send"))
                    sendMode = true;
                else if (arg.startsWith("--symbol="))
                    targetSymbolId = Integer.parseInt(arg.substring("--symbol=".length()));
                else if (arg.startsWith("--radius="))
                    radius = Double.parseDouble(arg.substring("--radius=".length()));
                else if (arg.startsWith("--speed="))
                    speed = Double.parseDouble(arg.substring("--speed=".length()));
                else if (arg.startsWith("--forward="))
                    forwardPort = Integer.parseInt(arg.substring("--forward=".length()));
                else if (arg.startsWith("--port="))
                    port = Integer.parseInt(arg.substring("--port=".length()));
                else
                    port = Integer.parseInt(arg);
            } catch (NumberFormatException e) {
                printUsage();
                System.exit(0);
            }
        }

        StringBuilder found = new StringBuilder();
        if (findReacTIVision(found)) {
            System.out.println("[OK] reacTIVision detected at: " + found);
        } else {
            System.out.println("[WARN] reacTIVision not found in the standard install locations.");
            System.out.println("       macOS:   /Applications/reacTIVision*/reacTIVision.app");
            System.out.println("       Windows: %ProgramFiles%\\reacTIVision\\reacTIVision.exe");
            System.out.println("       You can still run this monitor if another TUIO tracker is sending.");
        }

        if (sendMode) {
            int symbol = targetSymbolId >= 0 ? targetSymbolId : 7;
            try {
                runSender(port, symbol, radius, speed);
            } catch (Exception e) {
                System.out.println("Send mode failed: " + e.getMessage());
                System.exit(1);
            }
            return;
        }

        OSCPortOut forwardOut = null;
        if (forwardPort > 0) {
            try {
                forwardOut = new OSCPortOut(InetAddress.getByName("127.0.0.1"), forwardPort);
                System.out.println("Forwarding TUIO to Unity at 127.0.0.1:" + forwardPort
                        + " (set TuioUdpReceiver listenPort to " + forwardPort + " in Unity).");
            } catch (Exception e) {
                System.out.println("Could not create forwarder to port " + forwardPort + ": " + e.getMessage());
                System.exit(1);
            }
        }

        TuioMonitor monitor = new TuioMonitor(targetSymbolId, forwardOut);
        TuioClient client = new TuioClient(port);
        client.addTuioListener(monitor);
        try {
            client.connect();
        } catch (Exception e) {
            System.out.println("Could not listen on UDP port " + port + ": " + e.getMessage()
                    + " (is Unity or another TUIO app already bound to it?)");
            System.exit(1);
        }

        System.out.println("Listening for TUIO messages on UDP port " + port
                + (targetSymbolId >= 0 ? " (symbolId=" + targetSymbolId + " only)" : "")
                + ". Ctrl+C to quit.");
    }

    private static void printUsage() {
        System.out.println("usage:");
        System.out.println("  receive:   java TuioMonitor [port] [--symbol=<markerId>] [--port=<port>]");
        System.out.println("  forward:   java TuioMonitor --forward=<unityPort> [--symbol=<markerId>]");
        System.out.println("             (listens on --port, default 3333, and re-sends to Unity)");
        System.out.println("  send:      java TuioMonitor --send [--port=<unityPort>] [--symbol=<markerId>] [--radius=<0..0.5>] [--speed=<rad/s>]");
    }
}
