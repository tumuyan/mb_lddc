using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MusicBeePlugin
{
    public partial class Plugin
    {
        private MusicBeeApiInterface mbApiInterface;
        private PluginInfo about = new PluginInfo();
        private LddcClient lddcClient;
        
        public PluginInfo Initialise(IntPtr apiInterfacePtr)
        {
            mbApiInterface = new MusicBeeApiInterface();
            mbApiInterface.Initialise(apiInterfacePtr);
            
            lddcClient = new LddcClient(mbApiInterface);
            
            about.PluginInfoVersion = PluginInfoVersion;
            about.Name = "LDDC Desktop Lyrics";
            about.Description = "Displaying precise lyrics on the desktop. \n利用LDDC在桌面上显示精准歌词。 \nLDDC: https://github.com/chenmozhijin/LDDC/releases \nmb_lddc: https://github.com/tumuyan/mb_lddc";
            about.Author = "tumuyan";
            about.TargetApplication = "";
            about.Type = PluginType.General;
            about.VersionMajor = 1;
            about.VersionMinor = 0;
            about.Revision = 0;
            about.MinInterfaceVersion = MinInterfaceVersion;
            about.MinApiRevision = MinApiRevision;
            about.ReceiveNotifications = (ReceiveNotificationFlags.PlayerEvents | ReceiveNotificationFlags.TagEvents);
            about.ConfigurationPanelHeight = 0;
            
            return about;
        }
        
        public bool Configure(IntPtr panelHandle)
        {
            string dataPath = mbApiInterface.Setting_GetPersistentStoragePath();
            
            if (panelHandle != IntPtr.Zero)
            {
                Panel configPanel = (Panel)Panel.FromHandle(panelHandle);
                Label label = new Label();
                label.AutoSize = true;
                label.Location = new Point(0, 0);
                label.Text = "LDDC Desktop Lyrics Plugin - No configuration required";
                configPanel.Controls.Add(label);
            }
            
            return false;
        }
        
        public void SaveSettings()
        {
            string dataPath = mbApiInterface.Setting_GetPersistentStoragePath();
        }
        
        public void Close(PluginCloseReason reason)
        {
            if (lddcClient != null)
            {
                lddcClient.Shutdown();
                lddcClient = null;
            }
        }
        
        public void Uninstall()
        {
        }
        
        public void ReceiveNotification(string sourceFileUrl, NotificationType type)
        {
            if (lddcClient == null) return;
            
            switch (type)
            {
                case NotificationType.PluginStartup:
                    lddcClient.Initialize();
                    break;
                    
                case NotificationType.TrackChanged:
                    OnTrackChanged();
                    break;
                    
                case NotificationType.PlayStateChanged:
                    OnPlayStateChanged();
                    break;
                    
                case NotificationType.NowPlayingListEnded:
                    OnPlaybackStop();
                    break;
            }
        }
        
        private void OnTrackChanged()
        {
            if (lddcClient == null) return;
            
            var playState = mbApiInterface.Player_GetPlayState();
            if (playState == PlayState.Playing || playState == PlayState.Paused)
            {
                OnPlaybackStart();
                
                string artist = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.Artist);
                string title = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.TrackTitle);
                string album = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.Album);
                string trackNo = mbApiInterface.NowPlaying_GetFileTag(MetaDataType.TrackNo);
                string durationStr = mbApiInterface.NowPlaying_GetFileProperty(FilePropertyType.Duration);
                string path = mbApiInterface.NowPlaying_GetFileUrl();
                
                int duration = 0;
                if (!string.IsNullOrEmpty(durationStr))
                {
                    int.TryParse(durationStr, out duration);
                }
                
                var msg = new Dictionary<string, object>
                {
                    ["task"] = "chang_music",
                    ["path"] = path ?? "",
                    ["duration"] = duration,
                    ["send_time"] = GetUnixTime(),
                    ["playback_time"] = (int)(lddcClient.GetCurrentPosition() * 1000)
                };
                
                if (!string.IsNullOrEmpty(title))
                    msg["title"] = title;
                else
                    msg["title"] = null;
                
                if (!string.IsNullOrEmpty(artist))
                    msg["artist"] = artist;
                else
                    msg["artist"] = null;
                
                if (!string.IsNullOrEmpty(album))
                    msg["album"] = album;
                else
                    msg["album"] = null;
                
                if (!string.IsNullOrEmpty(trackNo))
                    msg["track"] = trackNo;
                else
                    msg["track"] = null;
                
                lddcClient.SendTask(msg);
            }
        }
        
        private void OnPlaybackStart()
        {
            if (lddcClient == null) return;
            
            var msg = new Dictionary<string, object>
            {
                ["id"] = lddcClient.GetId(),
                ["task"] = "start",
                ["send_time"] = GetUnixTime(),
                ["playback_time"] = (int)(lddcClient.GetCurrentPosition() * 1000)
            };
            
            lddcClient.SendTask(msg);
        }
        
        private void OnPlaybackStop()
        {
            if (lddcClient == null) return;
            
            var msg = new Dictionary<string, object>
            {
                ["task"] = "stop",
                ["send_time"] = GetUnixTime(),
                ["playback_time"] = (int)(lddcClient.GetCurrentPosition() * 1000)
            };
            
            lddcClient.SendTask(msg);
        }
        
        private void OnPlayStateChanged()
        {
            if (lddcClient == null) return;
            
            var playState = mbApiInterface.Player_GetPlayState();
            
            if (playState == PlayState.Paused)
            {
                var msg = new Dictionary<string, object>
                {
                    ["task"] = "pause",
                    ["send_time"] = GetUnixTime(),
                    ["playback_time"] = (int)(lddcClient.GetCurrentPosition() * 1000)
                };
                
                lddcClient.SendTask(msg);
            }
            else if (playState == PlayState.Playing)
            {
                var msg = new Dictionary<string, object>
                {
                    ["task"] = "proceed",
                    ["send_time"] = GetUnixTime(),
                    ["playback_time"] = (int)(lddcClient.GetCurrentPosition() * 1000)
                };
                
                lddcClient.SendTask(msg);
            }
        }
        
        private double GetUnixTime()
        {
            return (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        }
    }
}
