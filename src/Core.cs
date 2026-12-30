using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using WinRMCS;
using WinRMCS.Config;
using WinRMCS.Models;

namespace PortableWinRm
{
   

    public static class WsManXmlBuilder
    {
        private const string ResourceUri = "http://schemas.microsoft.com/wbem/wsman/1/windows/shell/cmd";

        public static string BuildCreateShell(string url)
        {
            string body = @"
                <rsp:Shell xmlns:rsp=""http://schemas.microsoft.com/wbem/wsman/1/windows/shell"">
                    <rsp:InputStreams>stdin</rsp:InputStreams>
                    <rsp:OutputStreams>stdout stderr</rsp:OutputStreams>
                </rsp:Shell>";

            return WrapEnvelope(url, "http://schemas.xmlsoap.org/ws/2004/09/transfer/Create", body);
        }

        public static string BuildCommand(string url, string shellId, string command)
        {
            string escapedCommand = SecurityElement.Escape(command);
            string body = $@"
                <rsp:CommandLine xmlns:rsp=""http://schemas.microsoft.com/wbem/wsman/1/windows/shell"">
                    <rsp:Command>{escapedCommand}</rsp:Command>
                </rsp:CommandLine>";

            return WrapEnvelope(url, "http://schemas.microsoft.com/wbem/wsman/1/windows/shell/Command", body, shellId);
        }

        public static string BuildSend(string url, string shellId, string commandId, string input)
        {
            string base64Input = Convert.ToBase64String(Encoding.UTF8.GetBytes(input));
            string body = $@"
                <rsp:Send xmlns:rsp=""http://schemas.microsoft.com/wbem/wsman/1/windows/shell"">
                    <rsp:Stream Name=""stdin"" CommandId=""{commandId}"">{base64Input}</rsp:Stream>
                </rsp:Send>";

            return WrapEnvelope(url, "http://schemas.microsoft.com/wbem/wsman/1/windows/shell/Send", body, shellId);
        }

        public static string BuildReceive(string url, string shellId, string commandId)
        {
            string body = $@"
                <rsp:Receive xmlns:rsp=""http://schemas.microsoft.com/wbem/wsman/1/windows/shell"">
                    <rsp:DesiredStream CommandId=""{commandId}"">stdout stderr</rsp:DesiredStream>
                </rsp:Receive>";

            return WrapEnvelope(url, "http://schemas.microsoft.com/wbem/wsman/1/windows/shell/Receive", body, shellId);
        }

        public static string BuildDeleteShell(string url, string shellId)
        {
            return WrapEnvelope(url, "http://schemas.microsoft.com/wbem/wsman/1/windows/shell/Delete", string.Empty, shellId)
                .Replace("http://schemas.microsoft.com/wbem/wsman/1/windows/shell/Delete",
                         "http://schemas.xmlsoap.org/ws/2004/09/transfer/Delete");
        }

        public static string ExtractXmlValue(string xml, string localName, string attrName = null, string attrValue = null)
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);

            foreach (XmlNode node in doc.GetElementsByTagName("*"))
            {
                if (node.LocalName == localName)
                {
                    if (attrName == null || node.Attributes?[attrName]?.Value == attrValue)
                        return node.InnerText;
                }
            }

            return string.Empty;
        }

        public static string ExtractStreamText(string xml, string streamName)
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);

            using (var ms = new MemoryStream())
            {
                foreach (XmlNode node in doc.GetElementsByTagName("*"))
                {
                    if (node.LocalName == "Stream" &&
                        node.Attributes?["Name"]?.Value == streamName &&
                        !string.IsNullOrEmpty(node.InnerText))
                    {
                        byte[] chunk = Convert.FromBase64String(node.InnerText.Trim());
                        ms.Write(chunk, 0, chunk.Length);
                    }
                }

                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        private static string WrapEnvelope(string url, string action, string body, string shellId = null)
        {
            string selector = string.IsNullOrEmpty(shellId)
                ? string.Empty
                : $@"<w:SelectorSet><w:Selector Name=""ShellId"">{shellId}</w:Selector></w:SelectorSet>";

            string bodyContent = string.IsNullOrEmpty(body) ? "<s:Body />" : $"<s:Body>{body}</s:Body>";

            return $@"
            <s:Envelope xmlns:s=""http://www.w3.org/2003/05/soap-envelope""
                        xmlns:a=""http://schemas.xmlsoap.org/ws/2004/08/addressing""
                        xmlns:w=""http://schemas.dmtf.org/wbem/wsman/1/wsman.xsd"">
                <s:Header>
                    <a:To>{url}</a:To>
                    <w:ResourceURI s:mustUnderstand=""true"">{ResourceUri}</w:ResourceURI>
                    <a:ReplyTo><a:Address s:mustUnderstand=""true"">http://schemas.xmlsoap.org/ws/2004/08/addressing/role/anonymous</a:Address></a:ReplyTo>
                    <a:Action s:mustUnderstand=""true"">{action}</a:Action>
                    <a:MessageID>uuid:{Guid.NewGuid()}</a:MessageID>
                    {selector}
                </s:Header>
                {bodyContent}
            </s:Envelope>";
        }
    }

    public class WinRmClient : IDisposable
    {

        private WinRmConfig _config;
        private readonly HttpClient _httpClient;

        public string ShellId { get; private set; }
        public string CommandId { get; private set; }


        public WinRmClient(WinRmConfig config)
        {

            _config = config;
            var handler = new HttpClientHandler
            {
                Credentials = new NetworkCredential(config.Username, config.Password)
            };

            _httpClient = new HttpClient(handler);
        }

        public async Task OpenShellAsync()
        {
            string xml = WsManXmlBuilder.BuildCreateShell(_config.EndpointUrl);
            string response = await SendSoapAsync(xml);
            ShellId = WsManXmlBuilder.ExtractXmlValue(response, "Selector", "Name", "ShellId");

            if (string.IsNullOrEmpty(ShellId))
                throw new InvalidOperationException("Failed to retrieve ShellId from server response.");
        }

        public async Task StartCommandAsync(string command)
        {
            EnsureShellOpen();
            string xml = WsManXmlBuilder.BuildCommand(_config.EndpointUrl, ShellId, command);
            string response = await SendSoapAsync(xml);
            CommandId = WsManXmlBuilder.ExtractXmlValue(response, "CommandId");

            if (string.IsNullOrEmpty(CommandId))
                throw new InvalidOperationException("Failed to retrieve CommandId from server response.");
        }

        public async Task SendInputAsync(string input)
        {
            EnsureCommandRunning();
            string xml = WsManXmlBuilder.BuildSend(_config.EndpointUrl, ShellId, CommandId, input);
            await SendSoapAsync(xml);
        }

        public async Task<ReceiveResult> ReceiveOutputAsync()
        {
            EnsureCommandRunning();
            string xml = WsManXmlBuilder.BuildReceive(_config.EndpointUrl, ShellId, CommandId);
            string response = await SendSoapAsync(xml);

            string stdout = WsManXmlBuilder.ExtractStreamText(response, "stdout");
            string stderr = WsManXmlBuilder.ExtractStreamText(response, "stderr");
            bool isDone = response.Contains("CommandState/Done");

            return new ReceiveResult(stdout, stderr, isDone);
        }

        public async Task CloseShellAsync()
        {
            if (string.IsNullOrEmpty(ShellId)) return;

            string xml = WsManXmlBuilder.BuildDeleteShell(_config.EndpointUrl, ShellId);
            await SendSoapAsync(xml);
            ShellId = null;
            CommandId = null;
        }

        private async Task<string> SendSoapAsync(string xml)
        {
            using (var content = new StringContent(xml, Encoding.UTF8, "application/soap+xml"))
            {
                HttpResponseMessage response = await _httpClient.PostAsync(_config.EndpointUrl, content);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
        }

        private void EnsureShellOpen()
        {
            if (string.IsNullOrEmpty(ShellId))
                throw new InvalidOperationException("Shell is not open. Call OpenShellAsync first.");
        }

        private void EnsureCommandRunning()
        {
            EnsureShellOpen();
            if (string.IsNullOrEmpty(CommandId))
                throw new InvalidOperationException("No active command. Call StartCommandAsync first.");
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }

}