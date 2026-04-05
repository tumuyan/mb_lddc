using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MusicBeePlugin
{
    public class LddcClient
    {
        private Socket sock;
        private int id;
        private int version;
        private Thread commandThread;
        private Thread startThread;
        private string commandLine;
        private bool inited = false;
        private List<Dictionary<string, object>> tasks = new List<Dictionary<string, object>>();
        private StringBuilder receivedMsgBuffer = new StringBuilder();
        
        private const int REQUIRED_VERSION = 1;
        
        private Plugin.MusicBeeApiInterface mbApiInterface;
        
        public LddcClient(Plugin.MusicBeeApiInterface apiInterface)
        {
            mbApiInterface = apiInterface;
        }
        
        public void Initialize()
        {
            if (!LoadCommandLine())
            {
                MessageBox.Show("Failed to load command line from info.json. Please run the LDDC main program at least once.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            
            startThread = new Thread(new ThreadStart(StartService));
            startThread.IsBackground = true;
            startThread.Start();
        }
        
        public void Shutdown()
        {
            var j = new Dictionary<string, object>
            {
                ["id"] = id,
                ["task"] = "del_instance"
            };
            
            SendMessage(j);
            
            if (sock != null)
            {
                try
                {
                    sock.Shutdown(SocketShutdown.Both);
                    sock.Close();
                }
                catch { }
            }
        }
        
        private bool LoadCommandLine()
        {
            try
            {
                string localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
                if (string.IsNullOrEmpty(localAppData))
                {
                    return false;
                }
                
                string path = Path.Combine(localAppData, "LDDC", "info.json");
                if (!File.Exists(path))
                {
                    return false;
                }
                
                string jsonContent = File.ReadAllText(path, Encoding.UTF8);
                var info = JsonHelper.Parse(jsonContent);
                
                if (info != null && info.ContainsKey("Command Line"))
                {
                    commandLine = info["Command Line"].ToString();
                    return true;
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        private string ExecuteCommand(string cmd)
        {
            try
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c \"{cmd}\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                
                var process = System.Diagnostics.Process.Start(startInfo);
                string result = "";
                
                while (!process.StandardOutput.EndOfStream)
                {
                    string line = process.StandardOutput.ReadLine();
                    result += line + "\n";
                    
                    if (IsValidPort(line.Trim()))
                    {
                        return line.Trim();
                    }
                }
                
                process.WaitForExit();
                
                if (IsValidPort(result.Trim()))
                {
                    return result.Trim();
                }
                
                return "";
            }
            catch
            {
                return "";
            }
        }
        
        private bool IsValidPort(string portStr)
        {
            if (string.IsNullOrEmpty(portStr) || portStr.Length > 5)
            {
                return false;
            }
            
            foreach (char c in portStr)
            {
                if (!char.IsDigit(c))
                {
                    return false;
                }
            }
            
            if (int.TryParse(portStr, out int port))
            {
                return port >= 0 && port <= 65535;
            }
            
            return false;
        }
        
        private void StartService()
        {
            if (string.IsNullOrEmpty(commandLine)) return;
            
            string cmd = commandLine + " --get-service-port";
            string result = "";
            
            try
            {
                result = ExecuteCommand(cmd);
            }
            catch
            {
                MessageBox.Show("Unable to get LDDC service port", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            
            int port = 0;
            try
            {
                port = int.Parse(result);
            }
            catch
            {
                MessageBox.Show($"Invalid port number received. Result: {result}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            
            if (!ConnectToService(port))
            {
                MessageBox.Show("Failed to connect to service.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            
            var jMsg = new Dictionary<string, object>
            {
                ["task"] = "new_desktop_lyrics_instance",
                ["pid"] = System.Diagnostics.Process.GetCurrentProcess().Id,
                ["available_tasks"] = new List<object> { "play", "pause", "stop", "prev", "next" },
                ["info"] = new Dictionary<string, object>
                {
                    ["name"] = "mb_lddc",
                    ["repo"] = "https://github.com/chenmozhijin/foo_lddc",
                    ["ver"] = "0.0.2"
                }
            };
            
            SendMessage(jMsg);
            
            string responseStr;
            if (ReadMessage(out responseStr))
            {
                try
                {
                    var response = JsonHelper.Parse(responseStr);
                    if (response != null)
                    {
                        if (response.ContainsKey("v"))
                        {
                            version = Convert.ToInt32(response["v"]);
                        }
                        if (response.ContainsKey("id"))
                        {
                            id = Convert.ToInt32(response["id"]);
                        }
                    }
                }
                catch
                {
                    MessageBox.Show("Failed to parse JSON response.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            
            if (version < REQUIRED_VERSION)
            {
                MessageBox.Show("Incompatible version of LDDC service.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            
            commandThread = new Thread(new ThreadStart(ProcessCommands));
            commandThread.IsBackground = true;
            commandThread.Start();
            
            inited = true;
            foreach (var task in tasks)
            {
                SendTask(task);
            }
            tasks.Clear();
        }
        
        private bool ConnectToService(int port)
        {
            try
            {
                sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                sock.Connect("127.0.0.1", port);
                return sock.Connected;
            }
            catch
            {
                return false;
            }
        }
        
        private void SendMessage(Dictionary<string, object> message)
        {
            if (sock == null || !sock.Connected)
            {
                return;
            }
            
            try
            {
                string jsonStr = JsonHelper.Serialize(message);
                byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonStr);
                byte[] lengthBytes = BitConverter.GetBytes((uint)jsonBytes.Length);
                
                if (BitConverter.IsLittleEndian)
                {
                    Array.Reverse(lengthBytes);
                }
                
                sock.Send(lengthBytes);
                sock.Send(jsonBytes);
            }
            catch
            {
            }
        }
        
        public void SendTask(Dictionary<string, object> task)
        {
            if (inited)
            {
                task["id"] = id;
                SendMessage(task);
            }
            else
            {
                tasks.Add(task);
            }
        }
        
        private bool ReadMessage(out string responseStr)
        {
            responseStr = "";
            
            if (sock == null || !sock.Connected)
            {
                return false;
            }
            
            try
            {
                if (receivedMsgBuffer.Length > 0)
                {
                    responseStr = receivedMsgBuffer.ToString();
                    receivedMsgBuffer.Clear();
                    return true;
                }
                
                byte[] lengthBuffer = new byte[4];
                int received = sock.Receive(lengthBuffer);
                if (received <= 0) return false;
                
                uint length = BitConverter.ToUInt32(lengthBuffer, 0);
                if (BitConverter.IsLittleEndian)
                {
                    Array.Reverse(lengthBuffer);
                    length = BitConverter.ToUInt32(lengthBuffer, 0);
                }
                
                byte[] buffer = new byte[length];
                int totalReceived = 0;
                
                while (totalReceived < length)
                {
                    int toReceive = Math.Min(8192, (int)(length - totalReceived));
                    received = sock.Receive(buffer, totalReceived, toReceive, SocketFlags.None);
                    if (received <= 0) break;
                    totalReceived += received;
                }
                
                if (totalReceived > 0)
                {
                    responseStr = Encoding.UTF8.GetString(buffer, 0, totalReceived);
                }
                
                return totalReceived == length;
            }
            catch
            {
                return false;
            }
        }
        
        private void ProcessCommands()
        {
            while (sock != null && sock.Connected)
            {
                string msg;
                if (!ReadMessage(out msg))
                {
                    break;
                }
                
                try
                {
                    var command = JsonHelper.Parse(msg);
                    if (command != null)
                    {
                        HandleCommand(command);
                    }
                }
                catch
                {
                    MessageBox.Show("Failed to parse command JSON.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        
        private void HandleCommand(Dictionary<string, object> command)
        {
            if (!command.ContainsKey("task")) return;
            
            string task = command["task"].ToString();
            
            try
            {
                switch (task)
                {
                    case "play":
                        mbApiInterface.Player_PlayPause();
                        break;
                    case "pause":
                        if (mbApiInterface.Player_GetPlayState() == Plugin.PlayState.Playing)
                        {
                            mbApiInterface.Player_PlayPause();
                        }
                        break;
                    case "stop":
                        mbApiInterface.Player_Stop();
                        break;
                    case "prev":
                        mbApiInterface.Player_PlayPreviousTrack();
                        break;
                    case "next":
                        mbApiInterface.Player_PlayNextTrack();
                        break;
                }
            }
            catch
            {
            }
        }
        
        public int GetId()
        {
            return id;
        }
        
        public double GetCurrentPosition()
        {
            try
            {
                return mbApiInterface.Player_GetPosition() / 1000.0;
            }
            catch
            {
                return 0;
            }
        }
    }
}
