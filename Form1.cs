using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DTX01_NGWorkStation
{
    public partial class Form1: Form
    {
        List<StationInfo> stations = new List<StationInfo>
        {
            new StationInfo { Id=13, Name="二保與SN燒錄", HasNG=true, NeedPcbaSN=true },
            new StationInfo { Id=5,  Name="PCBA板測", HasNG=true, NeedPcbaSN=true },
            new StationInfo { Id=1,  Name="電芯分選機", HasNG=true, NeedCellSN=true },
            new StationInfo { Id=2,  Name="電池磚組裝", HasNG=false },
            new StationInfo { Id=3,  Name="雷射焊接機", HasNG=false },
            new StationInfo { Id=4,  Name="電池磚測試", HasNG=true, NeedCorePackSN=true },
            new StationInfo { Id=6,  Name="半成品測試", HasNG=true, NeedCorePackSN=true, NeedPcbaSN=true, NeedLabelSN=true },
            new StationInfo { Id=7,  Name="成品測試站", HasNG=true, NeedLabelSN=true },
            new StationInfo { Id=8,  Name="氣密測試站", HasNG=true, NeedLabelSN=true },
            new StationInfo { Id=14, Name="製造日期燒錄", HasNG=true, NeedLabelSN=true },
            new StationInfo { Id=9,  Name="成品外觀檢測", HasNG=true, NeedLabelSN=true },
            new StationInfo { Id=10, Name="成品包裝", HasNG=false },
            new StationInfo { Id=11, Name="打棧板", HasNG=false },
            new StationInfo { Id=12, Name="OBA品保抽檢", HasNG=true, NeedLabelSN=true },
            new StationInfo { Id=100,  Name="倍速線組裝", HasNG=true, NeedCorePackSN=true }
        };

        private bool flag_sn_validation = true;
        private Dictionary<int, List<DateTime>> stationSaveTimes = new Dictionary<int, List<DateTime>>();

        public Form1()
        {
            InitializeComponent();
            // 將工站名稱加入下拉式選單 (假設有一個 ComboBox 叫 comboBoxStations)
            foreach (var s in stations)
            {
                if (s.HasNG)
                    comboBoxStations.Items.Add(s.Name);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void comboBoxStations_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 取得選中的工站名稱
            string selectedStationName = comboBoxStations.SelectedItem as string;
            if (string.IsNullOrEmpty(selectedStationName))
            {
                textBoxLabelSN.Enabled = false;
                return;
            }

            // 根據名稱找到對應的 StationInfo
            var station = stations.FirstOrDefault(s => s.Name == selectedStationName);
            if (station != null)
            {
                textBoxLabelSN.Enabled = station.NeedLabelSN;
                textBoxPcbaSN.Enabled = station.NeedPcbaSN;
                textBoxCorePackSN.Enabled = station.NeedCorePackSN;
                textBoxCellSN.Enabled = station.NeedCellSN;
            }
            else
            {
                textBoxLabelSN.Enabled = false;
                textBoxPcbaSN.Enabled = false;
                textBoxCorePackSN.Enabled = false;
                textBoxCellSN.Enabled = false;
            }
            ClearAllSnTextbox();
            SetDisabledTextBoxesToNA();
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void buttonSave_Click(object sender, EventArgs e)
        {
            if (ValidateRequiredFields() == true)
            {
                if(flag_sn_validation == true)
                {
                    if(ValidateSnFormat() == true)
                    {
                        // do nothing
                    }
                    else
                    {
                        // return
                        return;
                    }
                }
                string selectedStationName = comboBoxStations.SelectedItem as string;
                int stationId = -1;
                if (!string.IsNullOrEmpty(selectedStationName))
                {
                    var station = stations.FirstOrDefault(s => s.Name == selectedStationName);
                    if (station != null)
                        stationId = station.Id;
                }
                
                if (stationId != -1)
                {
                    CheckStationSaveLimit(stationId);
                }

                SaveCSV(); // 儲存到 CSV 檔案
                MessageBox.Show("資料已儲存！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearAllInputs(); // 清空所有輸入欄位
            }
        }

        string EscapeForNaiveCsv(string field)
        {
            if (string.IsNullOrEmpty(field)) return "";

            // 移除換行
            field = field.Replace("\r", "").Replace("\n", "\\n");

            // 移除或替換逗號
            field = field.Replace(",", ";");

            // 移除或替換雙引號
            field = field.Replace("\"", "'");

            return field;
        }

        private void SaveCSV() 
        {
            string dir = "./saves";
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string file = Path.Combine(dir, DateTime.Now.ToString("yyyy-MM-dd") + ".csv");
            bool writeHeader = !File.Exists(file) || new FileInfo(file).Length == 0;
            var lines = new List<string>();

            if (writeHeader)
                lines.Add("Timestamp,StationId,StationName,LabelSn,PcbaSn,CorePackSn,CellSn,Memo");

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            int stationId = -1;
            string stationName = "";
            string selectedStationName = comboBoxStations.SelectedItem.ToString();
            if (!string.IsNullOrEmpty(selectedStationName))
            {
                var station = stations.FirstOrDefault(s => s.Name == selectedStationName);
                if (station != null)
                    stationId = station.Id;
                    stationName = station.Name;
            }
            string labelSn = textBoxLabelSN.Text;
            string pcbaSn = textBoxPcbaSN.Text;
            string corePackSn = textBoxCorePackSN.Text;
            string cellSn = textBoxCellSN.Text;
            string memo = EscapeForNaiveCsv(textBoxMemo.Text);

            lines.Add($"{timestamp},{stationId},{stationName},{labelSn},{pcbaSn},{corePackSn},{cellSn},{memo}");

            // 使用 UTF-8 BOM 編碼寫入，確保中文不會亂碼
            using (var sw = new StreamWriter(file, true, new UTF8Encoding(true)))
            {
                foreach (var line in lines)
                    sw.WriteLine(line);
            }
        }

        // 檢查所有 Enabled 的 TextBox 是否都有填寫
        private bool ValidateRequiredFields()
        {
            // 檢查 ComboBox 是否有選擇
            if (comboBoxStations.SelectedIndex < 0)
            {
                comboBoxStations.Focus();
                MessageBox.Show("請選擇工站！", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            foreach (Control c in this.Controls)
            {
                if (c is TextBox tb && tb.Enabled)
                {
                    if (string.IsNullOrWhiteSpace(tb.Text))
                    {
                        tb.Focus();
                        MessageBox.Show("請填寫所有必填欄位！", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
            }
            return true;
        }

        // 清空所有 TextBox 及 ComboBox
        private void ClearAllInputs()
        {
            foreach (Control c in this.Controls)
            {
                if (c is TextBox tb)
                    tb.Text = "";
                else if (c is ComboBox cb)
                    cb.SelectedIndex = -1;
            }
        }

        // 清空所有 TextBox
        private void ClearAllSnTextbox()
        {
            foreach (Control c in this.Controls)
            {
                if (c is TextBox tb) {
                    if (tb.Name.EndsWith("SN"))
                    {
                        tb.Text = "";
                    }
                }
            }
        }

        private void SetDisabledTextBoxesToNA()
        {
            foreach (Control c in this.Controls)
            {
                if (c is TextBox tb && !tb.Enabled)
                {
                    tb.Text = "N/A";
                }
            }
        }

        public static bool ValidateCorePackSN(string sn)
        {
            if (string.IsNullOrEmpty(sn))
                return false;

            string pattern = @"^0101-CORE-[0-9A-Z][0-9]{4}$";
            return Regex.IsMatch(sn, pattern);
        }

        public static bool ValidateBmsSN(string sn)
        {
            if (string.IsNullOrEmpty(sn))
                return false;

            string pattern = @"^0101-BMS-[0-9A-Z][0-9]{4}$";
            return Regex.IsMatch(sn, pattern);
        }

        public static bool ValidateLabelSN(string sn)
        {
            if (string.IsNullOrEmpty(sn))
                return false;

            string pattern = @"^PD2231[0-9A-Z][0-9]{4}$";
            return Regex.IsMatch(sn, pattern);
        }

        private bool ValidateSnFormat()
        {
            // CorePackSN
            if (textBoxCorePackSN.Enabled && !string.IsNullOrWhiteSpace(textBoxCorePackSN.Text))
            {
                if (!ValidateCorePackSN(textBoxCorePackSN.Text))
                {
                    MessageBox.Show("CorePack SN 格式錯誤！", "格式錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBoxCorePackSN.Focus();
                    return false;
                }
            }
            // BmsSN
            if (textBoxPcbaSN.Enabled && !string.IsNullOrWhiteSpace(textBoxPcbaSN.Text))
            {
                if (!ValidateBmsSN(textBoxPcbaSN.Text))
                {
                    MessageBox.Show("BMS SN 格式錯誤！", "格式錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBoxPcbaSN.Focus();
                    return false;
                }
            }
            // LabelSN
            if (textBoxLabelSN.Enabled && !string.IsNullOrWhiteSpace(textBoxLabelSN.Text))
            {
                if (!ValidateLabelSN(textBoxLabelSN.Text))
                {
                    MessageBox.Show("Label SN 格式錯誤！", "格式錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    textBoxLabelSN.Focus();
                    return false;
                }
            }
            return true;
        }

        static void RunRelayCmd(string arguments)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "./usb_relay/hidusb-relay-cmd.exe", // exe 檔名稱
                Arguments = arguments,             // 傳入的參數
                RedirectStandardOutput = true,     // 如果要讀回程式輸出
                RedirectStandardError = true,
                UseShellExecute = false,           // 必須關掉，才能重導輸出
                CreateNoWindow = true              // 不要跳出黑視窗
            };

            using (var proc = Process.Start(psi))
            {
                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                proc.WaitForExit();

                if (!string.IsNullOrEmpty(output))
                    Console.WriteLine("Output: " + output);
                if (!string.IsNullOrEmpty(error))
                    Console.WriteLine("Error: " + error);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // 範例：開啟 Relay1
            RunRelayCmd("id=QAAMZ on 1");
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // 範例：關閉所有 Relay
            RunRelayCmd("id=QAAMZ off all");
        }

        private void checkBoxBypass_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBoxBypass.Checked)
            {
                flag_sn_validation = false;
            }
            else
            {
                flag_sn_validation = true;
            }
        }

        private bool CheckStationSaveLimit(int stationId)
        {
            var now = DateTime.Now;
            if (!stationSaveTimes.ContainsKey(stationId))
                stationSaveTimes[stationId] = new List<DateTime>();

            // 移除一小時前的紀錄
            stationSaveTimes[stationId] = stationSaveTimes[stationId]
                .Where(t => (now - t).TotalHours < 1).ToList();

            // 新增這次的儲存時間
            stationSaveTimes[stationId].Add(now);

            // 判斷是否超過三筆
            if (stationSaveTimes[stationId].Count >= 3)
            {
                RunRelayCmd("id=QAAMZ on 1");
                MessageBox.Show("一小時內已經有三筆相同工站的資料，請停線檢查！", "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return true;
            }
            return false;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            labelDateTime.Text = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
        }

        private void textBoxLabelSN_TextChanged(object sender, EventArgs e)
        {
            if (textBoxLabelSN.Text.StartsWith("PDEL2231,")) 
            { 
                textBoxLabelSN.Text = textBoxLabelSN.Text.Replace("PDEL2231,", "");
            }
        }
    }
}
