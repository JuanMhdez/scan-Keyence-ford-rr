using CAM_SCAN_FORD_RR.RuncardWebService;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Deployment.Application;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace CAM_SCAN_FORD_RR
{
    public partial class Main: Form
    {
        public Main()
        {
            InitializeComponent();

            if (ApplicationDeployment.IsNetworkDeployed)
            {
                //Get App Version
                Version ver = ApplicationDeployment.CurrentDeployment.CurrentVersion;
                lblVersion.Text = ver.Major + "." + ver.Minor + "." + ver.Build + "." + ver.Revision;
            }
        }

        bool complete = false;
        string serialScan = "";
        string firstResult = "1";
        string secondResult = "1";
        int side = 1;

        //Conexión a Runcard
        runcard_wsdlPortTypeClient client = new runcard_wsdlPortTypeClient("runcard_wsdlPort");
        INIFile config = new INIFile(Directory.GetCurrentDirectory() + "\\config.ini");

        //Datos del config
        string machineId = "";
        string opcode = "";
        string ip = "";
        int port = 0;

        //Datos de Runcard
        string msg = "";
        int error = 0;

        private void Main_Load(object sender, EventArgs e)
        {
            try
            {
                //Obtención de las configuraciones
                ip = config.Read("CAMARA_CONN", "ip");
                opcode = config.Read("SETTINGS", "opcode");
                machineId = config.Read("SETTINGS", "machineId");
                port = Convert.ToInt32(config.Read("CAMARA_CONN", "port"));

                //Borra los datos por defecto
                lblMessage.Text = "";
            }
            catch (Exception ex)
            {
                //Retroalimentación
                Message message = new Message();
                message.msg = "Error al obtener la configuración, reiniciar";
                message.ShowDialog();

                //Log
                File.AppendAllText("logError.txt", DateTime.Now.ToString("G") + ",Error al obtener la configuración:" + ex.Message + "\n");

                //Cierra la aplicación
                this.Close();
            }
        }

        private void Main_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2 | e.KeyCode == Keys.Enter)
            {



                try
                {

                    //Conexión a la clase CVX
                    CVX cvx = new CVX();
                    CVXResponseCode res = new CVXResponseCode();

                    //Datos variables
                    bool isRunmode;
                    int readExecNo;
                    string resultData;
                    int targetExecNo = 0;

                    //Si no puede realizar conexión
                    if (!cvx.Connect(ip, port, 2000))
                    {
                        //Retroalimentación
                        Message message = new Message();
                        message.msg = "No se pudo conectar al dispositivo";
                        message.ShowDialog();

                        //Log
                        File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "No se pudo conectar al dispositivo\n");
                        return;
                    }

                    //Verifica si el estado es en ejecución
                    res = cvx.ReadRunSetupMode(out isRunmode);


                    //Si no lo está lo activa
                    if (!isRunmode)
                        res = cvx.SetRunMode();

                    //Realiza el Trigger
                    res = cvx.Trigger(out resultData);


                    //Si hubo TimeOut o el resultado es null
                    if (res == CVXResponseCode.Timeout | resultData == null)
                    {
                        lblMessage.Text = "Información no recibida";
                        tLayoutMessage.BackColor = Color.FromArgb(179, 25, 25);

                        //Log
                        File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "Información no recibida\n");
                    }
                    else
                    {

                        string[] splitData = resultData.Split('\r');

                        bool result = true;

                        int numero;

                        if (int.TryParse(splitData[0],out numero))
                        {
                            if (numero == 0)
                            {
                                result = false;
                            }
                        }
                        else
                        {
                            MessageBox.Show("Tipo de dato invalido");
                        }

                        

                        //for (int i = 0; i < 9; i++)
                        //{
                        //    if (int.TryParse(splitData[i],out numero ))
                        //    {
                        //        if (numero == 0)
                        //        {
                        //            result = false;
                        //            break;
                        //        }
                        //    }
                        //}

                    //    MessageBox.Show("Serial: "+splitData[9]);

                        if (!result)
                        {

                            transaction(splitData[1], "HOLD");
                        }
                        else
                        {
                            transaction(splitData[1], "MOVE");

                        }

                    }


                    //Cierra la conexión
                    cvx.Dispose();

                }
                catch (Exception ex)
                {

                    MessageBox.Show("Error " + ex.Message);
                }
               
            }
        }

        private void transaction(string serial, string transaction)
        {
            try
            {
                string serialClean = "";
                foreach (char c in serial)
                {
                    if (!char.IsControl(c))
                    {
                        serialClean += c;
                    }
                }


                //Status Serial
                var getStatus = client.getUnitStatus(serialClean, out error, out msg);

                

                //Si no hubo error en el status y es Opcode correcto
                if (getStatus.status == "IN QUEUE" & getStatus.opcode == opcode & error == 0 | getStatus.status == "IN PROGRESS" & getStatus.opcode == opcode & error == 0)
                {
                    try
                    {
                        //Transacción
                        transactionItem transItem = new transactionItem();
                        transItem.warehouseloc = "PRODUCTION FLOOR";
                        transItem.warehousebin = "WIP";
                        transItem.workorder = getStatus.workorder;
                        transItem.serial = getStatus.serial;
                        transItem.transaction = transaction;
                        transItem.trans_qty = 1;
                        transItem.machine_id = machineId;
                        transItem.username = "ftest";
                        transItem.opcode = opcode;
                        transItem.seqnum = getStatus.seqnum;
                        transItem.comment = "MATERIAL SOSPECHOSO";

                        //Inputs/BOM Data
                        dataItem[] inputData = new dataItem[] { };
                        bomItem[] bomData = new bomItem[] { };

                        //Transactions
                        var tran = client.transactUnit(transItem, inputData, bomData, out msg);

                        //Si avanzo correctamente
                        if (msg.Contains("ADVANCE successfully"))
                        {
                            //Retroalimentación
                            lblMessage.Text = getStatus.serial + " Completado.";
                            tLayoutMessage.BackColor = Color.ForestGreen;

                            //Log
                            File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "," + msg + "\n");
                        }
                        else if (msg.Contains("HOLD"))
                        {
                            //Retroalimentación
                            lblMessage.Text = getStatus.serial + " enviada a HOLD.";
                            tLayoutMessage.BackColor = Color.FromArgb(179, 25, 25);

                            //Log
                            File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "," + msg + "\n");
                        }
                        else
                        {
                            //Retroalimentación
                            lblMessage.Text = getStatus.serial + " NO completado.";
                            tLayoutMessage.BackColor = Color.FromArgb(179, 25, 25);

                            //Log
                            File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "," + msg + "\n");
                        }
                    }
                    catch (Exception ex)
                    {
                        //Retroalimentación
                        Message message = new Message();
                        message.msg = "Error al dar el pase.";
                        message.ShowDialog();

                        //Log
                        File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "," + ex.Message + "\n");
                    }
                }
                else if (error == 0)
                {
                    var listOpcode = client.getWorkOrderStepInstructions(getStatus.workorder, getStatus.seqnum.ToString(), out error, out msg);

                    //Retroalimentación
                    lblMessage.Text = "Pieza sin flujo: " + getStatus.serial + "," + listOpcode.opdesc + "," + getStatus.status + ".";
                    tLayoutMessage.BackColor = Color.FromArgb(179, 25, 25);

                    //Log
                    File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + ",Pieza sin flujo: " + getStatus.serial + "," + getStatus.opcode + "," + getStatus.status + "\n");
                }
                else if (error != 0)
                {
                    //Retroalimentación
                    Message message = new Message();
                    message.msg = "Error al obtener el status.";
                    message.ShowDialog();

                    //Log
                    File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "," + msg + "\n");
                }
            }
            catch (Exception ex)
            {
                //Retroalimentación
                Message message = new Message();
                message.msg = "Error al obtener el status.";
                message.ShowDialog();

                //Log
                File.AppendAllText(Directory.GetCurrentDirectory() + "\\log.txt", DateTime.Now.ToString("G") + "," + ex.Message + "\n");
            }
        }

        private void btnRestart_Click(object sender, EventArgs e)
        {
            //Retroalimentación
            lblMessage.Text = "";
            tLayoutMessage.BackColor = Color.White;

            complete = false;
            serialScan = "";
            firstResult = "1";
            secondResult = "1";
            side = 1;

            this.Focus();
        }
    }
}

class INIFile
{
    public string filePath;

    [DllImport("kernel32")]
    public static extern long WritePrivateProfileString(string section,
    string key,
    string val,
    string filePath);

    [DllImport("kernel32")]
    public static extern int GetPrivateProfileString(string section,
    string key,
    string def,
    StringBuilder retVal,
    int size,
    string filePath);

    public INIFile(string filePath)
    {
        this.filePath = filePath;
    }

    public void Write(string section, string key, string value)
    {
        WritePrivateProfileString(section, key, value, this.filePath);
    }

    public string Read(string section, string key)
    {
        StringBuilder SB = new StringBuilder(255);
        int i = GetPrivateProfileString(section, key, "", SB, 255, this.filePath);
        return SB.ToString();
    }

    public string FilePath
    {
        get { return this.filePath; }
        set { this.filePath = value; }
    }
}