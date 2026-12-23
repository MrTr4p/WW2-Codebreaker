using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Codebreaker
{
    public sealed class CommandResult
    {
        public string Output;
        public int ExitCode;
        public bool TimedOut;
    }

    /// <summary>
    /// Real Linux Bash/Python, in a bubblewrap namespace containing only the mission
    /// workspace and read-only system runtimes. No host home or network is mounted.
    /// No unrestricted execution fallback is allowed.
    /// </summary>
    public sealed class TerminalRuntime : IDisposable
    {
        public string Workspace { get; }
        public Func<string,string> PaddingOracle { get; set; }
        public const string OraclePrefix = "__CB_PADDING__ ";
        public bool Available { get; private set; }
        public string Status { get; private set; } = "Checking runtime...";
        public bool Busy => Volatile.Read(ref busy) != 0;
        private readonly object processLock = new object();
        private Process activeProcess;
        private int busy;
        private bool disposed;
        private const int OutputLimit = 48000;
        public const string StarterScript = @"from pathlib import Path

# Analyze the message on paper, then set your shift (0 to 25).
SHIFT = None
INPUT = 'captures/selected.txt'
OUTPUT = 'notes/decrypted.txt'
message = Path(INPUT).read_text().strip()
if not isinstance(SHIFT, int) or not 0 <= SHIFT <= 25:
    raise ValueError('Set SHIFT to the value you analyzed (0 to 25).')
alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'
plain = ''.join(alphabet[(alphabet.index(c) - SHIFT) % 26]
                if c in alphabet else c for c in message.upper())
print(plain)
Path(OUTPUT).write_text(plain + '\n')
";
        public const string VigenereScript = @"from pathlib import Path

# Analyze the repeating period and letter shifts, then set your keyword.
KEYWORD = ''
INPUT = 'captures/selected.txt'
OUTPUT = 'notes/decrypted.txt'
message = Path(INPUT).read_text().upper().strip()
key = KEYWORD.upper()
if not 1 <= len(key) <= 12 or any(not 'A' <= c <= 'Z' for c in key):
    raise ValueError('Set KEYWORD to your analyzed key (1 to 12 letters).')
plain = ''
position = 0
for c in message:
    if 'A' <= c <= 'Z':
        plain += chr(65 + (ord(c) - ord(key[position % len(key)])) % 26)
        position += 1
    else:
        plain += c
print(plain)
Path(OUTPUT).write_text(plain + '\n')
";
        public const string FrequencyScript = @"from collections import Counter
from pathlib import Path

message = Path('captures/selected.txt').read_text().upper()
letters = Counter(c for c in message if 'A' <= c <= 'Z')
for letter, count in letters.most_common():
    print(f'{letter}  {count:3}  ' + '#' * count)
";

        public TerminalRuntime(string workspace, bool initializeWorkspace = true)
        {
            Workspace = Path.GetFullPath(workspace);
            Directory.CreateDirectory(Path.Combine(Workspace, "captures"));
            Directory.CreateDirectory(Path.Combine(Workspace, "notes"));
            Directory.CreateDirectory(Path.Combine(Workspace, "scripts"));
            if (!initializeWorkspace) return;
            SaveScript(StarterScript);
            SaveScript(CipherPython.AesTemplate,"aes.py");
            File.WriteAllText(Path.Combine(Workspace,"scripts","aes_core.py"),AesPython.Library);
            File.WriteAllText(Path.Combine(Workspace,"scripts","padding_oracle.py"),OraclePython.Library);
            File.WriteAllText(Path.Combine(Workspace, "scripts", "vigenere.py"), VigenereScript);
            File.WriteAllText(Path.Combine(Workspace, "scripts", "frequency.py"), FrequencyScript);
            File.WriteAllText(Path.Combine(Workspace, "scripts", "methods.py"), CipherPython.Template);
            File.WriteAllText(Path.Combine(Workspace, "scripts", "cipher_tools.py"), CipherPython.Library);
            File.WriteAllText(Path.Combine(Workspace, "network-map.txt"), NetworkMap.Scan + "\n");
            File.WriteAllText(Path.Combine(Workspace, "briefing.txt"),
                "OPERATION CODEBREAKER / SIGNALS INTELLIGENCE\n" +
                "Ten methods: Caesar, Atbash, Rail Fence, Affine, substitution, columnar, Vigenere, Playfair, reused-pad XOR and AES-128.\n" +
                "Cipher bench: ten interactive instruments, Field evidence, and Choose new operation.\n" +
                "Open the case file (F2), then PAPER for pencil drafts, pattern highlighting and trial grids.\n" +
                "Enemy callsigns: FALCON, WOLF, SUPPLY, HARBOR. Command conversations change each session.\n" +
                "Mixed sessions allow six/eight/ten minutes for easy/medium/hard. Defend 12 cities; capture four strongholds.\n" +
                "Missing an ATTACK order loses the city named in that round. Decode DEFEND to capture an undefended stronghold.\n" +
                "Set your trial in scripts/methods.py, or use SHIFT/KEYWORD in the original templates. No script chooses a key.\n" +
                "This is a fictional secure-tunnel exercise. T-02 has maintenance access at both endpoints.\n" +
                "Read briefing for a listening lead. On R-01: net connect <lead-ip>, sniff. Inspect source/destination IPs.\n" +
                "On T-02: net connect <source-ip> <destination-ip>. Use tunnel inspect, then tunnel trust <ip> for each peer.\n" +
                "Insert: mitm <source-ip> <destination-ip>. It exposes the inner cipher, not plaintext.\n" +
                "R-01 sniff records metadata only in captures/tunnel_*.meta.txt.\n" +
                "Orders repeat; switch channels and wait for the next transmission if needed.\n");
        }

        public async Task ProbeAsync()
        {
            if (!File.Exists("/usr/bin/bwrap") || !File.Exists("/usr/bin/python3") ||
                !File.Exists("/bin/bash") || !File.Exists("/usr/bin/timeout"))
            {
                Available = false;
                Status = "Real terminal requires Linux with bubblewrap, Bash, Python 3 and coreutils.";
                return;
            }
            var result = await ExecuteInternal("python3 -c 'print(\"CODEBREAKER_RUNTIME_READY\")'");
            Available = result.ExitCode == 0 && result.Output.Contains("CODEBREAKER_RUNTIME_READY");
            Status = Available ? "Bash + Python 3 / isolated workspace" :
                "Runtime unavailable: " + result.Output;
        }

        public void Capture(Transmission packet)
        {
            string path = Path.Combine(Workspace, "captures", packet.FileName);
            File.WriteAllText(path, packet.Ciphertext + "\n");
            File.WriteAllText(Path.Combine(Workspace,"notes","mission-"+packet.SessionNumber.ToString("000")+"-evidence.txt"),packet.Evidence??"");
            File.WriteAllText(Path.ChangeExtension(path, ".meta.txt"),
                $"FROM: {packet.Sender}\nTO: {packet.Recipient}\nFROM IP: {packet.SenderAddress}\nTO IP: {packet.RecipientAddress}\nCHANNEL: {packet.Channel}\n" +
                "SESSION: " + packet.SessionNumber + "\nMISSION SECONDS: " + packet.SentAt.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "\nSOURCE: CODEBREAKER trusted tunnel proxy\nLAYER: inner cipher / still encrypted\n");
            if (!File.Exists(Path.Combine(Workspace, "captures", "selected.txt"))) Select(packet);
        }

        public void CaptureTunnel(TunnelObservation observation)
        {
            File.WriteAllText(Path.Combine(Workspace, "captures", observation.FileName),
                $"FROM: {observation.Sender}\nTO: {observation.Recipient}\nFROM IP: {observation.SenderAddress}\nTO IP: {observation.RecipientAddress}\nCHANNEL: {observation.Channel}\n" +
                "SESSION: " + observation.SessionNumber + "\nMISSION SECONDS: " + observation.SentAt.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "\n" +
                "SOURCE: R-01 passive receiver\nLAYER: authenticated tunnel / encrypted envelope\n" +
                "PAYLOAD: unavailable to a passive observer\n");
        }

        public void Select(Transmission packet)
        {
            File.WriteAllText(Path.Combine(Workspace, "captures", "selected.txt"), packet.Ciphertext + "\n");
            File.WriteAllText(Path.Combine(Workspace,"captures","selected-known.txt"),packet.KnownText??"");
            File.WriteAllText(Path.Combine(Workspace,"captures","selected-reference.txt"),packet.KnownCipher??"");
            File.WriteAllText(Path.Combine(Workspace,"selected-evidence.txt"),packet.Evidence??"");
            File.WriteAllText(Path.Combine(Workspace,"captures","selected-oracle.txt"),packet.Id+" "+packet.SessionNumber);
        }

        public void SaveScript(string content, string filename = "crack.py")
        {
            if (filename != "crack.py" && filename != "vigenere.py" && filename != "frequency.py" && filename != "methods.py" && filename != "aes.py")
                throw new ArgumentException("Choose an existing Python script.");
            File.WriteAllText(Path.Combine(Workspace, "scripts", filename), content);
        }

        public string ReadDecryption()
        {
            string path = Path.Combine(Workspace, "notes", "decrypted.txt");
            if (!File.Exists(path)) return null;
            using (var reader = new StreamReader(path))
            {
                char[] buffer = new char[8192];
                int count = reader.Read(buffer, 0, buffer.Length);
                return new string(buffer, 0, count);
            }
        }

        public Task<CommandResult> RunAsync(string command)
        {
            if (!Available) return Task.FromResult(new CommandResult { ExitCode = 127, Output = Status });
            return ExecuteInternal(command);
        }

        private Task<CommandResult> ExecuteInternal(string command)
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
                return Task.FromResult(new CommandResult { ExitCode = 1, Output = "A command is already running." });
            return Task.Run(() =>
            {
                var stdout = new StringBuilder();
                bool truncated = false;
                object outputLock = new object();
                StreamWriter oracleInput=null;
                void Append(string text)
                {
                    lock(outputLock)
                    {
                        int remaining=OutputLimit-stdout.Length;
                        int take=Math.Min(text.Length,Math.Max(0,remaining));
                        stdout.Append(text,0,take);
                        if(take<text.Length)truncated=true;
                    }
                }
                void Line(string line,bool newline)
                {
                    if(line.StartsWith(OraclePrefix,StringComparison.Ordinal))
                    {
                        string reply=PaddingOracle==null?"ERROR No simulated endpoint is attached.":PaddingOracle(line.Substring(OraclePrefix.Length));
                        lock(outputLock){oracleInput.WriteLine(reply);oracleInput.Flush();}
                    }
                    else Append(line+(newline?"\n":""));
                }
                void Pump(StreamReader reader)
                {
                    // Bound incomplete lines while allowing a batch of 256 forged CBC blocks.
                    var pending=new StringBuilder();bool oversized=false;
                    int next;
                    while((next=reader.Read())!=-1)
                        {
                            if(next=='\n')
                            {
                                if(oversized)Append(pending+"\n");else Line(pending.ToString(),true);
                                pending.Clear();oversized=false;
                            }
                            else
                            {
                                pending.Append((char)next);
                                if(pending.Length>=32768){Append(pending.ToString());pending.Clear();oversized=true;}
                            }
                        }
                    if(pending.Length>0){if(oversized)Append(pending.ToString());else Line(pending.ToString(),false);}
                }
                try
                {
                    // timeout wraps the entire PID namespace, including shell descendants.
                    string args = "--signal=TERM --kill-after=1s 6s /usr/bin/bwrap " +
                        "--unshare-all --new-session --die-with-parent --clearenv " +
                        "--ro-bind /usr /usr --ro-bind /lib /lib " +
                        (Directory.Exists("/lib64") ? "--ro-bind /lib64 /lib64 " : "") +
                        "--symlink usr/bin /bin --symlink usr/sbin /sbin " +
                        "--proc /proc --dev /dev --tmpfs /tmp " +
                        "--bind " + Quote(Workspace) + " /workspace --chdir /workspace " +
                        "--setenv PATH /usr/bin:/bin --setenv HOME /workspace " +
                        "--setenv LANG C.UTF-8 --setenv PYTHONDONTWRITEBYTECODE 1 " +
                        "/bin/bash --noprofile --norc -c " +
                        Quote("ulimit -t 4 -f 8192 -v 262144 -n 64; " + command);
                    var start = new ProcessStartInfo("/usr/bin/timeout", args)
                    {
                        UseShellExecute = false, RedirectStandardOutput = true,
                        RedirectStandardError = true, RedirectStandardInput = true, CreateNoWindow = true
                    };
                    using (var process = new Process { StartInfo = start })
                    {
                        lock (processLock)
                        {
                            if (disposed) return new CommandResult { ExitCode = -1, Output = "Runtime closed." };
                            activeProcess = process;
                            process.Start();
                        }
                        oracleInput=process.StandardInput;
                        var stdoutTask = Task.Run(() => Pump(process.StandardOutput));
                        var stderrTask = Task.Run(() => Pump(process.StandardError));
                        if (!process.WaitForExit(8500))
                        {
                            process.Kill();
                            process.WaitForExit();
                            Task.WaitAll(stdoutTask, stderrTask);
                            return new CommandResult { ExitCode = 124, TimedOut = true, Output = "Execution stopped after 6 seconds." };
                        }
                        Task.WaitAll(stdoutTask, stderrTask);
                        int code = process.ExitCode;
                        if (truncated) stdout.AppendLine("\n[Output limited to 48 KB. Redirect long output to a file.]");
                        if (code == 124 || code == 137) stdout.AppendLine("\n[Execution limit reached. Check loops and memory use.]");
                        return new CommandResult
                        { ExitCode = code, TimedOut = code == 124 || code == 137, Output = stdout.ToString() };
                    }
                }
                catch (Exception ex)
                { return new CommandResult { ExitCode = -1, Output = ex.Message }; }
                finally
                {
                    lock (processLock) activeProcess = null;
                    Interlocked.Exchange(ref busy, 0);
                }
            });
        }

        private static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        public void Dispose()
        {
            lock (processLock)
            {
                disposed = true;
                try { if (activeProcess != null && !activeProcess.HasExited) activeProcess.Kill(); }
                catch (InvalidOperationException) { }
            }
        }
    }
}
