using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Windows.Networking;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Windows.UI.Popups;
using System.Net;
using System.Diagnostics;
using System.Xml;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Windows.UI;

namespace BiliBili.UWP.Helper
{
    /*
     使用流程
     1、初始化此类
     2、订阅HasDanmu事件
     3、调用Start方法开始
     4、
         */
    public class BiliLiveDanmu : IDisposable
    {

        public enum LiveDanmuTypes
        {
            //观众
            Viewer,
            //弹幕
            Danmu,
            //礼物
            Gift,
            //欢迎
            Welcome,
            //系统信息
            SystemMsg
        }
        public delegate void HasDanmuHandel(LiveDanmuModel value);
        public event HasDanmuHandel HasDanmu;

        private MessageWebSocket socket;
        private DispatcherTimer timer;
        private bool disposed, joined, sending;
        public int delay = 100;
        public event Action<string> StatusChanged;
        private readonly Windows.UI.Core.CoreDispatcher dispatcher = Window.Current.Dispatcher;

        public async void Start(int roomid, long userId)
        {
            if (disposed || socket != null) return;
            StatusChanged?.Invoke("正在连接直播弹幕…");
            try
            {
                var config = await WebAuth.GetJsonAsync($"https://api.live.bilibili.com/room/v1/Danmu/getConf?room_id={roomid}&platform=pc&player=web");
                if (disposed) return;
                var data = config["data"] as JObject;
                var server = (data?["host_server_list"] as JArray)?.FirstOrDefault();
                var host = (string)server?["host"];
                if ((int?)config["code"] != 0 || string.IsNullOrWhiteSpace(host) ||
                    Uri.CheckHostName(host) != UriHostNameType.Dns ||
                    !host.EndsWith(".bilibili.com", StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace((string)data["token"])) throw new InvalidDataException();
                var ws = new MessageWebSocket();
                socket = ws;
                ws.Control.MessageType = SocketMessageType.Binary;
                ws.MessageReceived += Receive;
                ws.Closed += Closed;
                await ws.ConnectAsync(new UriBuilder("wss", host, (int?)server["wss_port"] ?? 443, "/sub").Uri);
                if (disposed || socket != ws) return;
                var join = new JObject {
                    ["uid"] = userId, ["roomid"] = roomid, ["protover"] = 2,
                    ["platform"] = "web", ["type"] = 2, ["key"] = (string)data["token"]
                };
                await SendAsync(7, join.ToString(Newtonsoft.Json.Formatting.None));
                if (disposed || socket != ws) return;
                timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
                timer.Tick += Heartbeat;
                timer.Start();
            }
            catch (Exception) { Stop("弹幕暂不可用，可刷新直播间重试"); }
        }

        private async void Heartbeat(object sender, object args)
        {
            if (disposed || sending) return;
            if (!joined) { Stop("弹幕连接超时，可刷新直播间重试"); return; }
            try { await SendAsync(2, ""); }
            catch (Exception) { Stop("直播弹幕连接已中断"); }
        }

        private async Task SendAsync(uint operation, string body)
        {
            sending = true;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(body);
                using (var writer = new DataWriter(socket.OutputStream))
                {
                    writer.ByteOrder = ByteOrder.BigEndian;
                    writer.WriteUInt32((uint)bytes.Length + 16);
                    writer.WriteUInt16(16);
                    writer.WriteUInt16(1);
                    writer.WriteUInt32(operation);
                    writer.WriteUInt32(1);
                    if (bytes.Length != 0) writer.WriteBytes(bytes);
                    await writer.StoreAsync();
                    writer.DetachStream();
                }
            }
            finally { sending = false; }
        }

        private async void Closed(IWebSocket sender, WebSocketClosedEventArgs args)
        {
            try { await dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Normal,
                () => { if (sender == socket) Stop("直播弹幕已断开，可刷新重试"); }); }
            catch (Exception) { }
        }

        private async void Receive(MessageWebSocket sender, MessageWebSocketMessageReceivedEventArgs args)
        {
            try
            {
                byte[] wire;
                using (var reader = args.GetDataReader())
                {
                    if (reader.UnconsumedBufferLength > LivePackets.Limit) return;
                    wire = new byte[reader.UnconsumedBufferLength];
                    reader.ReadBytes(wire);
                }
                var messages = LivePackets.Decode(wire);
                if (messages.Count == 0) return;
                await dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Normal, () =>
                {
                    if (disposed || socket != sender) return;
                    foreach (var msg in messages)
                    {
                        try { Dispatch(msg); } catch (Exception) { }
                    }
                });
            }
            catch (Exception) { /* Ignore a malformed frame, keep media independent. */ }
        }

        private void Dispatch(JObject obj)
        {
            var command = ((string)obj["cmd"] ?? "").Split(':')[0];
            if (command == "JOIN")
            {
                if ((int?)obj["code"] != 0) { Stop("当前直播间弹幕连接未获授权"); return; }
                joined = true;
                StatusChanged?.Invoke("");
                return;
            }
            if (command == "DANMU_MSG")
            {
                var info = obj["info"] as JArray;
                if (info == null || info.Count < 3 || !(info[2] is JArray user) || user.Count < 2) return;
                var fields = info[0] as JArray;
                var sender = fields != null && fields.Count > 15 ? fields[15] as JObject : null;
                var m = new DanmuMsgModel { username = ClientData8.SenderName(sender, (string)user[1]), text = (string)info[1], emotes = ClientData8.Emotes(info[0], (string)info[1]), hasUL = Visibility.Collapsed };
                if (user.Count > 2 && (int?)user[2] == 1) m.isAdmin = Visibility.Visible;
                if (user.Count > 3 && (int?)user[3] == 1) m.isVip = Visibility.Visible;
                if (user.Count > 4 && (int?)user[4] == 1) m.isBigVip = Visibility.Visible;
                if (info.Count > 3 && info[3] is JArray medal && medal.Count >= 5)
                {
                    m.medal_lv = (string)medal[0]; m.medal_name = (string)medal[1];
                    m.medalColor = (string)medal[4]; m.hasMedal = Visibility.Visible;
                }
                if (info.Count > 4 && info[4] is JArray level && level.Count >= 3)
                {
                    m.ul = "UL" + (string)level[0]; m.ulColor = (string)level[2]; m.hasUL = Visibility.Visible;
                }
                HasDanmu?.Invoke(new LiveDanmuModel { type = LiveDanmuTypes.Danmu, value = m });
                return;
            }
            switch (obj["cmd"].ToString())
            {
                //case "DANMU_MSG":
                //    break;
                case "SEND_GIFT":
                    var g = new GiftMsgModel();
                    if (obj["data"] != null)
                    {
                        g.uname = obj["data"]["uname"].ToString();
                        g.action = obj["data"]["action"].ToString();
                        g.giftId = Convert.ToInt32(obj["data"]["giftId"].ToString());
                        g.giftName = obj["data"]["giftName"].ToString();
                        g.num = obj["data"]["num"].ToString();
                        g.uid = obj["data"]["uid"].ToString();
                        if (HasDanmu != null)
                        {
                            HasDanmu(new LiveDanmuModel() { type = LiveDanmuTypes.Gift, value = g });
                        }
                    }

                    break;
                case "SUPER_CHAT_MESSAGE":
                case "SUPER_CHAT_MESSAGE_JPN":
                    // 醒目留言（充电弹幕）使用与礼物相同的消息通道，沿用
                    // 现有右侧列表样式，避免旧客户端因未知 cmd 丢失消息。
                    var sc = obj["data"];
                    if (sc != null)
                    {
                        var chat = new GiftMsgModel
                        {
                            uname = (string)sc["user_info"]?["uname"] ?? (string)sc["uname"] ?? "",
                            action = "醒目留言",
                            giftName = (string)sc["message"] ?? "",
                            num = ((int?)sc["price"] ?? 0).ToString(),
                            uid = ((long?)sc["uid"] ?? (long?)sc["user_info"]?["uid"] ?? 0).ToString(),
                            giftId = 0
                        };
                        HasDanmu?.Invoke(new LiveDanmuModel { type = LiveDanmuTypes.Gift, value = chat });
                    }
                    break;
                case "WELCOME":
                    var w = new WelcomeMsgModel();
                    if (obj["data"] != null)
                    {
                        w.uname = obj["data"]["uname"].ToString();
                        w.uid = obj["data"]["uid"].ToString();
                        w.svip = obj["data"]["vip"].ToInt32() != 1;
                        if (HasDanmu != null)
                        {
                            HasDanmu(new LiveDanmuModel() { type = LiveDanmuTypes.Welcome, value = w });
                        }
                    }
                    break;
                case "SYS_MSG":
                    if (obj["msg"] != null)
                    {
                        if (HasDanmu != null)
                        {
                            HasDanmu(new LiveDanmuModel() { type = LiveDanmuTypes.SystemMsg, value = obj["msg"].ToString() });
                        }
                    }

                    break;
                default:

                    break;
            }
        }

        private void Stop(string status)
        {
            if (timer != null) { timer.Stop(); timer.Tick -= Heartbeat; timer = null; }
            var old = socket;
            socket = null;
            if (old != null)
            {
                old.MessageReceived -= Receive;
                old.Closed -= Closed;
                old.Dispose();
            }
            if (!disposed) StatusChanged?.Invoke(status);
        }
        public void Dispose()
        {
            disposed = true;
            Stop("");
            HasDanmu = null;
            StatusChanged = null;
        }

        public class LiveDanmuModel
        {

            public LiveDanmuTypes type { get; set; }
            public int viewer { get; set; }
            public object value { get; set; }

        }
        public class DanmuMsgModel
        {
            public Dictionary<string,string> emotes { get; set; }
            public string text { get; set; }
            public string username { get; set; }//昵称
                                                // public SolidColorBrush usernameColor { get; set; }//昵称颜色

            public string ul { get; set; }//等级
            public string ulColor { get; set; }//等级颜色
            public SolidColorBrush ul_color { get; set; }//勋章颜色


            public string user_title { get; set; }//头衔id（对应的是CSS名）

            public string vip { get; set; }
            public string medal_name { get; set; }//勋章

            public string medal_lv { get; set; }//勋章
            public string medalColor { get; set; }//勋章颜色
            public SolidColorBrush medal_color { get; set; }//勋章颜色

            public Visibility isAdmin { get; set; } = Visibility.Collapsed;
            public Visibility isVip { get; set; } = Visibility.Collapsed;
            public Visibility isBigVip { get; set; } = Visibility.Collapsed;
            public Visibility hasMedal { get; set; } = Visibility.Collapsed;
            public Visibility hasTitle { get; set; } = Visibility.Collapsed;
            public Visibility hasUL { get; set; } = Visibility.Visible;
            public string titleImg
            {
                get
                {
                    return Modules.LiveRoom.titleItems?.FirstOrDefault(x => x.identification == user_title)?.web_pic_url;
                }
            }
            public SolidColorBrush uname_color { get; set; }
            public SolidColorBrush content_color { get; set; }

        }
        public class GiftMsgModel
        {
            public string uname { get; set; }
            public string giftName { get; set; }
            public string action { get; set; }
            public string num { get; set; }
            public int giftId { get; set; }
            public string uid { get; set; }
        }
        public class WelcomeMsgModel
        {
            public string uname { get; set; }
            public string isadmin { get; set; }
            public string uid { get; set; }
            public bool svip { get; set; }

        }


    }



}
