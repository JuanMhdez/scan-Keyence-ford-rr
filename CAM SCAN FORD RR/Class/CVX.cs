using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CAM_SCAN_FORD_RR
{
    public enum CVXResponseCode
    {
        OK = 0, CommandError = 2, CommandDisabled = 3, ParameterError = 22, Timeout = 99
    }

    public class CVX : IDisposable
    {
        private Socket client;
        byte[] bytes = new byte[1024];
        char[] separator = { ',', '\r' };

        private string sendMessage(string req)
        {
            byte[] byteData = Encoding.UTF8.GetBytes(req);
            int bytesRead = client.Send(byteData);
            int bytesRec = client.Receive(bytes);
            return Encoding.ASCII.GetString(bytes, 0, bytesRec);
        }

        public bool Connect(string ip, int port, int timeout)
        {
            try
            {
                IPEndPoint remoteEP = new IPEndPoint(IPAddress.Parse(ip), port);
                client = new Socket(SocketType.Stream, ProtocolType.Tcp);
                client.ReceiveTimeout = timeout;
                client.Connect(remoteEP);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            client?.Shutdown(SocketShutdown.Both);
            client?.Close();
        }

        public CVXResponseCode ReadRunSetupMode(out bool isRunMode)
        {
            isRunMode = false;
            string res = sendMessage("MOR\r");

           

            string[] resSplit = res.Split(separator);

            if (String.Compare(resSplit[1], "MOR") == 0)
            {
                isRunMode = (String.Compare(resSplit[0], "0") == 0 ? true : false);
                return CVXResponseCode.OK;
            }

            return (CVXResponseCode)Convert.ToInt32(resSplit[1]);   // Return error code
        }

        public CVXResponseCode SetRunMode()
        {
            string res = sendMessage("RUN\r");

            string[] resSplit = res.Split(separator);
            if (String.Compare(resSplit[0], "RUN") == 0)
                return CVXResponseCode.OK;

            return (CVXResponseCode)Convert.ToInt32(resSplit[2]);
        }

        public CVXResponseCode ReadExecNo(out int execNo)
        {
            execNo = -1;
            string res = sendMessage("EXR\r");

            MessageBox.Show(res);


            string[] resSplit = res.Split(separator);
            if (String.Compare(resSplit[1], "EXR") == 0)
            {
                MessageBox.Show(String.Compare(resSplit[1], "EXR").ToString());
                execNo = Convert.ToInt32(resSplit[2]);
                return CVXResponseCode.OK;
            }

            return (CVXResponseCode)Convert.ToInt32(resSplit[2]);   // Return error code
        }

        public CVXResponseCode WriteExecNo(int execNo)
        {
            string res = sendMessage("EXW," + execNo + "\r");

            MessageBox.Show(res);


            string[] resSplit = res.Split(separator);
            if (String.Compare(resSplit[1], "EXW") == 0)
            {
                MessageBox.Show(String.Compare(resSplit[1], "EXW").ToString());
                return CVXResponseCode.OK;
            }

            return (CVXResponseCode)Convert.ToInt32(resSplit[2]);   // Return error code
        }

        public CVXResponseCode Trigger(out string resultData)
        {
            //TA
            string res = sendMessage("TRG\r");
            Thread.Sleep(300);
            //Console.WriteLine(res);

            //var res = resOrigin;

            string[] resSplit = res.Split(separator);

            if (String.Compare(resSplit[0], "TRG") == 0)
            {
                try
                {
                    int bytesRec = client.Receive(bytes);
                    resultData = Encoding.ASCII.GetString(bytes, 0, bytesRec);
                    return CVXResponseCode.OK;
                }
                catch (SocketException scktEx)
                {
                    if (scktEx.SocketErrorCode == SocketError.TimedOut)
                    {
                        resultData = null;
                        return CVXResponseCode.Timeout;
                    }
                }
            }

            resultData = null;
            return (CVXResponseCode)Convert.ToInt32(resSplit[2]);   // Return error code
        }
    }
}
