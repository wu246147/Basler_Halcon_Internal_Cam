using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Basler.Pylon;
using System.IO;
using System.Diagnostics;
using System.Threading;
using HalconDotNet;
using System.Drawing.Drawing2D;
using static BaslerCamera.MvCamera;

namespace BaslerCamera
{
    public partial class FormBaslerCam : Form
    {
        Cam cam = new Cam();

        HTuple hv_WindowHandle = null;
        bool _isAlter = false;

        Stopwatch stopWatch = new Stopwatch();
        public FormBaslerCam()
        {
            InitializeComponent();
            listView1.Columns[1].Width = panelWindow.Width - listView1.Columns[0].Width - 23;
            ButtonsEnable(false);

            HalconDotNet.HWindowControl hWindowControl1 = new HalconDotNet.HWindowControl();
            //hWindowControl1.BackColor = System.Drawing.Color.Black;
            //hWindowControl1.BorderColor = System.Drawing.Color.Black;
            //hWindowControl1.ImagePart = new System.Drawing.Rectangle(0, 0, 640, 480);
            hWindowControl1.Location = new System.Drawing.Point(0, 0);
            //hWindowControl1.Name = "hWindowControl1";
            hWindowControl1.Size = panelWindow.Size;
            //hWindowControl1.TabIndex = 0;
            hWindowControl1.WindowSize = panelWindow.Size;
            panelWindow.Controls.Add(hWindowControl1);
            hWindowControl1.Anchor = panelWindow.Anchor;
            HOperatorSet.SetWindowAttr("background_color", "black");
            HOperatorSet.OpenWindow(-1, -1, hWindowControl1.Width - 4, hWindowControl1.Height - 4, hWindowControl1.HalconWindow, "", "", out hv_WindowHandle);
            hWindowControl1.SizeChanged += HWindowControl1_SizeChanged;
        }

        private void HWindowControl1_SizeChanged(object sender, EventArgs e)
        {
            HWindowControl hWindowControl1 = (HWindowControl)sender;
            HOperatorSet.SetWindowExtents(hv_WindowHandle, -1, -1, hWindowControl1.Width - 4, hWindowControl1.Height - 4);

            listView1.Columns[1].Width = panelWindow.Width - listView1.Columns[0].Width - 23;
        }

        private void btn_FindCam_Click(object sender, EventArgs e)
        {
            if (cam.Find(out string[] names, out string[] SNs,out string[] ManufacturerNames, out MV_CC_DEVICE_INFO[] DeviceList))
            {
                comboBox_CamID.Items.Clear();
                ShowMessage("找到" + DeviceList.Length + "个相机");
                comboBox_CamID.Items.AddRange(SNs);
            }
            else
            {
                ShowMessage(cam.ErrMsg, Color.Red);
            }
        }

        private void btn_OpenCam_Click(object sender, EventArgs e)
        {
            if ("" == comboBox_CamID.Text ? cam.Open() : cam.OpenBySN(comboBox_CamID.Text))
            {
                ButtonsEnable(true);
                ShowMessage(cam.Name + "相机打开成功");

            }
            else
            {
                ShowMessage(comboBox_CamID.Text + "相机打开失败:" + cam.ErrMsg, Color.Red);
            }
        }
        Dictionary<string, HObject> Images = new Dictionary<string, HObject>();
        int Image序号 = -1;
        private void btn_OneShot_Click(object sender, EventArgs e)
        {
            Stopwatch sw = Stopwatch.StartNew();
            cam.SetLine2Inverter(true);

            bool bflag = cam.OneShot(out HImage ho_Image);
            cam.SetLine2Inverter(false);

            sw.Stop();
            if (bflag)
            {
                Image序号++;
                Images.Add(Image序号.ToString(), ho_Image);
                listBox图像列表.Items.Add(Image序号.ToString());
                listBox图像列表.SelectedIndex = listBox图像列表.Items.Count - 1;
            }
            else
            {
                ShowMessage(cam.ErrMsg, Color.Red);
            }
        }

        private void btn_KeepShot_Click(object sender, EventArgs e)
        {
            if (btn_KeepShot.Text == "连续采集")
            {
                cam.SetLine2Inverter(true);

                stopWatch.Reset();
                stopWatch.Start();
                cam.KeepShot(KeepShot);
                ShowMessage("连续采集开始");
                btn_KeepShot.Text = "停止采集";
            }
            else
            {
                cam.SetLine2Inverter(false);

                cam.StopGrabbing();
                stopWatch.Stop();
                ShowMessage("相机采集停止,采集时间：" + stopWatch.ElapsedMilliseconds);
                btn_KeepShot.Text = "连续采集";

                if (lastImage != null)
                {
                    Image序号++;
                    Images.Add(Image序号.ToString(), lastImage);
                    listBox图像列表.Items.Add(Image序号.ToString());
                    listBox图像列表.SelectedIndex = listBox图像列表.Items.Count - 1;
                }
            }
        }
        HObject lastImage = null;
        void KeepShot(HObject ho_Image)
        {
            lastImage = ho_Image;
            ShowCalibImage(ho_Image, false);
        }
        private void btn_CloseCam_Click(object sender, EventArgs e)
        {
            string name = cam.Name;
            cam.Close();
            ButtonsEnable(false);
            ShowMessage(name + "相机关闭");
        }

        private void btn_SetCamExposure_Click(object sender, EventArgs e)
        {
            if (cam.SetExposure((float)numericUpDown_time.Value))
            {
                ShowMessage("设置曝光：" + numericUpDown_time.Value);
            }
            else
            {
                ShowMessage("曝光设置失败:" + cam.ErrMsg, Color.Red);
            }
        }

        private void btn_GetCamExposure_Click(object sender, EventArgs e)
        {
            if (cam.GetExposure(out float exposure))
            {
                ShowMessage("曝光时间：" + exposure);
                numericUpDown_time.Value = (decimal)exposure;
            }
            else
            {
                ShowMessage("曝光时间获取失败：" + cam.ErrMsg, Color.Red);
            }
        }

        void ShowMessage(string text)
        {
            ShowMessage(text, Color.Transparent);
        }

        void ShowMessage(string text, Color color)
        {
            listView1.BeginInvoke(new Action(() =>
            {
                if (listView1.Items.Count > 15)
                {
                    listView1.Items.RemoveAt(15);
                }
                ListViewItem it = new ListViewItem(DateTime.Now.ToString());
                it.SubItems.Add(text);
                it.BackColor = color;
                listView1.Items.Insert(0, it);
            }));
        }


        void ShowImage(HObject hObject)
        {
            if (hObject == null)
            {
                HOperatorSet.ClearWindow(hv_WindowHandle);
                return;
            }
            //if (hObject is HImage)
            {
                HOperatorSet.GetImageSize(hObject, out HTuple w, out HTuple h);
                HTuple row, column, width, height;
                HOperatorSet.GetWindowExtents(hv_WindowHandle, out row, out column, out width, out height);

                double wndRatio = width.D / height.D;
                double imgRatio = w.D / h.D;
                int beginRow, beginCol, endRow, endCol;
                if (wndRatio > imgRatio)
                {
                    beginRow = 0;
                    endRow = (int)h.D;
                    beginCol = (int)((w.D - h.D * wndRatio) / 2d);
                    endCol = (int)(w.D - (w.D - h.D * wndRatio) / 2d);
                }
                else
                {
                    beginRow = (int)(-(w.D / wndRatio - h.D) / 2d);
                    endRow = (int)(h.D + (w.D / wndRatio - h.D) / 2d);
                    beginCol = 0;
                    endCol = (int)w.D;
                }

                HOperatorSet.SetPart(hv_WindowHandle, beginRow, beginCol, endRow, endCol);
            }
            HOperatorSet.DispObj(hObject, hv_WindowHandle);
        }
        void ShowHObject(HObject hObject)
        {
            if (hObject == null)
            {
                HOperatorSet.ClearWindow(hv_WindowHandle);
                return;
            }
            HOperatorSet.DispObj(hObject, hv_WindowHandle);
        }

        void ButtonsEnable(bool flag)
        {
            btn_CloseCam.Enabled = flag;
            btn_GetCamExposure.Enabled = flag;
            btn_KeepShot.Enabled = flag;
            btn_OneShot.Enabled = flag;
            btn_SetCamExposure.Enabled = flag;

            comboBox_CamID.Enabled = !flag;
            btn_OpenCam.Enabled = !flag;
        }

        private void comboBox_CamID_TextChanged(object sender, EventArgs e)
        {

        }

        private void mainForm_Load(object sender, EventArgs e)
        {

        }


        private void mainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                cam.Close();
                ShowMessage("关闭相机");
            }
            catch { }
        }

        private void FormBaslerCam_Paint(object sender, PaintEventArgs e)
        {
            Control control = (Control)sender;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;//抗锯齿

            GraphicsPath graphicsPath = new GraphicsPath();
            if (control.ClientRectangle.Width > 0 && control.ClientRectangle.Height > 0)
            {
                graphicsPath.AddRectangle(control.ClientRectangle);
                LinearGradientBrush brush = new LinearGradientBrush(control.ClientRectangle, Color.FromArgb(100, 212, 225), Color.FromArgb(100, 162, 225), LinearGradientMode.BackwardDiagonal);
                g.FillPath(brush, graphicsPath);
            }
        }
        private void button浏览描述文件_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "请选择要加载的描述文件";
            openFileDialog.Filter = "描述文件|*.descr";
            if (DialogResult.OK == openFileDialog.ShowDialog())
            {
                textBox描述文件路径.Text = openFileDialog.FileName;
            }
            openFileDialog.Dispose();
        }



        private HTuple GetCalibHandle(HTuple imageW, HTuple imageH)
        {
            HTuple hv_StartParameters = new HTuple();
            //hv_StartParameters[0] = "area_scan_division";
            hv_StartParameters[0] = (double)numericUpDown焦距.Value * 0.001;
            hv_StartParameters[1] = 0;
            hv_StartParameters[2] = (double)numericUpDown像元宽.Value * 1e-06;
            hv_StartParameters[3] = (double)numericUpDown像元高.Value * 1e-06;
            hv_StartParameters[4] = imageW / 2;//图像中心x
            hv_StartParameters[5] = imageH / 2;//图像中心y
            hv_StartParameters[6] = imageW;//图像宽
            hv_StartParameters[7] = imageH;//图像高
            //hv_StartParameters[8] = 

            HOperatorSet.CreateCalibData("calibration_object", 1, 1, out HTuple hv_CalibHandle);
            HOperatorSet.SetCalibDataCamParam(hv_CalibHandle, 0, "area_scan_division", hv_StartParameters);
            if (textBox描述文件路径.Text == "")
            {
                throw new Exception("未加载描述文件");
            }
            else
            {
                try
                {
                    HOperatorSet.SetCalibDataCalibObject(hv_CalibHandle, 0, textBox描述文件路径.Text);
                }
                catch (Exception ex)
                {
                    throw new Exception("描述文件异常：" + ex.Message);
                }
            }
            return hv_CalibHandle;
        }

        private void listBox图像列表_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBox图像列表.SelectedIndex != -1)
            {
                string key = (string)listBox图像列表.SelectedItem;
                HObject ho_Image = Images[key];

                ShowCalibImage(ho_Image);
            }
        }

        private void ShowCalibImage(HObject ho_Image, bool 显示异常信息 = true)
        {
            try
            {
                HTuple hv_TmpCtrl_FindCalObjParNames = new HTuple();
                hv_TmpCtrl_FindCalObjParNames[0] = "gap_tolerance";
                hv_TmpCtrl_FindCalObjParNames[1] = "alpha";
                hv_TmpCtrl_FindCalObjParNames[2] = "skip_find_caltab";
                HTuple hv_TmpCtrl_FindCalObjParValues = new HTuple();
                hv_TmpCtrl_FindCalObjParValues[0] = 1;
                hv_TmpCtrl_FindCalObjParValues[1] = 1;
                hv_TmpCtrl_FindCalObjParValues[2] = "false";

                HOperatorSet.GetImageSize(ho_Image, out HTuple width, out HTuple height);
                HTuple hv_CalibHandle = GetCalibHandle(width, height);

                //HOperatorSet.FindCalibObject(ho_Image, hv_CalibHandle, 0, 0, ImageID, hv_TmpCtrl_FindCalObjParNames, hv_TmpCtrl_FindCalObjParValues);
                HOperatorSet.FindCalibObject(ho_Image, hv_CalibHandle, 0, 0, 0, hv_TmpCtrl_FindCalObjParNames, hv_TmpCtrl_FindCalObjParValues);
                //HOperatorSet.GetCalibDataObservPoints(hv_CalibHandle, 0, 0, ImageID, out HTuple hv_TmpCtrl_MarkRows, out HTuple hv_TmpCtrl_MarkColumns, out HTuple hv_TmpCtrl_Ind, out HTuple hv_CameraPose);
                HOperatorSet.GetCalibDataObservPoints(hv_CalibHandle, 0, 0, 0, out HTuple hv_TmpCtrl_MarkRows, out HTuple hv_TmpCtrl_MarkColumns, out HTuple hv_TmpCtrl_Ind, out HTuple hv_CameraPose);
                HOperatorSet.GenCrossContourXld(out HObject ho_Cross, hv_TmpCtrl_MarkRows, hv_TmpCtrl_MarkColumns, 16, 0.785398);
                int m_index = hv_TmpCtrl_MarkRows.Length / 2;
                int x_index = m_index + (int)Math.Sqrt(hv_TmpCtrl_MarkRows.Length) / 2;
                int y_index = hv_TmpCtrl_MarkRows.Length - (int)Math.Sqrt(hv_TmpCtrl_MarkRows.Length) / 2 - 1;
                HOperatorSet.GenContourPolygonXld(out HObject xline, new HTuple(hv_TmpCtrl_MarkRows[m_index].D, hv_TmpCtrl_MarkRows[x_index].D), new HTuple(hv_TmpCtrl_MarkColumns[m_index].D, hv_TmpCtrl_MarkColumns[x_index].D));
                HOperatorSet.GenContourPolygonXld(out HObject yline, new HTuple(hv_TmpCtrl_MarkRows[m_index].D, hv_TmpCtrl_MarkRows[y_index].D), new HTuple(hv_TmpCtrl_MarkColumns[m_index].D, hv_TmpCtrl_MarkColumns[y_index].D));

                ShowImage(ho_Image);
                HOperatorSet.SetColored(hv_WindowHandle, 12);
                ShowHObject(ho_Cross);
                HOperatorSet.SetColor(hv_WindowHandle, "red");
                ShowHObject(xline);
                HOperatorSet.SetTposition(hv_WindowHandle, hv_TmpCtrl_MarkRows[x_index], hv_TmpCtrl_MarkColumns[x_index]);
                HOperatorSet.WriteString(hv_WindowHandle, "X");
                HOperatorSet.SetColor(hv_WindowHandle, "green");
                ShowHObject(yline);
                HOperatorSet.SetTposition(hv_WindowHandle, hv_TmpCtrl_MarkRows[y_index], hv_TmpCtrl_MarkColumns[y_index]);
                HOperatorSet.WriteString(hv_WindowHandle, "Y");
            }
            catch (Exception ex)
            {
                ShowImage(ho_Image);
                if (显示异常信息)
                {
                    ShowMessage(ex.Message, Color.Red);
                }
            }
        }

        private void button移除_Click(object sender, EventArgs e)
        {
            if (listBox图像列表.SelectedIndex != -1)
            {
                string key = (string)listBox图像列表.SelectedItem;
                Images.Remove(key);
                listBox图像列表.Items.Remove(listBox图像列表.SelectedItem);
            }
        }

        private void button移除全部_Click(object sender, EventArgs e)
        {
            Images.Clear();
            listBox图像列表.Items.Clear();
            Image序号 = -1;
        }
        private void button加载图像_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Multiselect = true;
            openFileDialog.Title = "请选择要加载的图片";
            openFileDialog.Filter = "所有文件|*.*";
            if (DialogResult.OK == openFileDialog.ShowDialog())
            {
                foreach (var item in openFileDialog.FileNames)
                {
                    try
                    {
                        HOperatorSet.ReadImage(out HObject ho_Image, item);
                        //HOperatorSet.MirrorImage(ho_Image, out ho_Image, "column");
                        string key = Path.GetFileName(item);
                        Images.Add(key, ho_Image);
                        listBox图像列表.Items.Add(key);
                        listBox图像列表.SelectedIndex = listBox图像列表.Items.Count - 1;
                        Image序号++;
                    }
                    catch (Exception ex)
                    {
                        ShowMessage($"加载{item}失败：" + ex.Message, Color.Red);
                    }
                }
            }
            openFileDialog.Dispose();
        }
        private void button保存图像_Click(object sender, EventArgs e)
        {
            if (listBox图像列表.SelectedIndex != -1)
            {
                string key = (string)listBox图像列表.SelectedItem;
                HObject ho_Image = Images[key];
                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Title = "选择要保存的位置";
                sfd.Filter = "PNG(*.png)|*.png|Bitmap(*.bmp)|*.bmp|Tiff(*.tif)|*.tif|JPEG(*.jpg)|*.jpg|所有文件(*.*)|*.*";
                if (DialogResult.OK == sfd.ShowDialog())
                {
                    string path = sfd.FileName;
                    string format = Path.GetExtension(path);
                    try
                    {
                        switch (format)
                        {
                            case ".png":
                                HOperatorSet.WriteImage(ho_Image, "png", 0, path);//=png 6
                                break;
                            case ".bmp":
                                HOperatorSet.WriteImage(ho_Image, "bmp", 0, path);
                                break;
                            case ".tif":
                                HOperatorSet.WriteImage(ho_Image, "tiff", 0, path);
                                break;
                            case ".jpg":
                                HOperatorSet.WriteImage(ho_Image, "jpeg", 0, path);//=jpeg 50~60
                                break;
                            default:
                                return;
                        }
                        ShowMessage("图片保存成功");
                    }
                    catch (Exception ex)
                    {
                        ShowMessage(ex.Message, Color.Red);
                    }
                }
                sfd.Dispose();
            }
        }
        private void button保存全部图像_Click(object sender, EventArgs e)
        {
            if (Images.Count > 0)
            {
                FolderBrowserDialog folder = new FolderBrowserDialog();
                folder.Description = "选择要保存的文件夹位置";
                if (DialogResult.OK == folder.ShowDialog())
                {
                    foreach (var name in Images.Keys)
                    {
                        try
                        {
                            string filePath = $"{folder.SelectedPath}\\{Path.GetFileNameWithoutExtension(name)}.png";

                            //同名重命名
                            int i = 1;
                            while (File.Exists(filePath))
                            {
                                i++;
                                filePath = $"{folder.SelectedPath}\\{Path.GetFileNameWithoutExtension(name)}({i}).png";
                            }

                            HOperatorSet.WriteImage(Images[name], "png", 0, filePath);//=png 6
                        }
                        catch (Exception ex)
                        {
                            ShowMessage(ex.Message, Color.Red);
                        }
                    }
                    ShowMessage("全部图片保存完成");
                }
            }
        }
        private void button设为原位_Click(object sender, EventArgs e)
        {
            if (listBox图像列表.SelectedIndex != -1)
            {
                string key = (string)listBox图像列表.SelectedItem;
                ho_原位图像 = Images[key].Clone();
                textBox原位图像名称路径.Text = key.ToString();
            }
        }

        HTuple hv_CameraParameters = null;
        private void ShowCameraParameters()
        {
            if (hv_CameraParameters != null)
            {
                if (hv_CameraParameters.Length == 8)
                {
                    //ShowMessage($"像元宽:{hv_CameraParameters[2].D * 1e06},像元高:{hv_CameraParameters[3].D * 1e06},焦距:{hv_CameraParameters[0].D * 1000:0.0000},Kappa:{hv_CameraParameters[1].D:0.0000}," +
                    //    $"Cx:{hv_CameraParameters[4].D:0.00},Cy:{hv_CameraParameters[5].D:0.00},图像宽:{hv_CameraParameters[6].D},图像高:{hv_CameraParameters[7].D},");

                    textBox像元宽.Text = $"{hv_CameraParameters[2].D * 1e06:G6}";
                    textBox像元高.Text = $"{hv_CameraParameters[3].D * 1e06:G6}";
                    textBox焦距.Text = $"{hv_CameraParameters[0].D * 1000:G6}";
                    textBoxKappa.Text = $"{hv_CameraParameters[1].D:G6}";
                    textBox中心x.Text = $"{hv_CameraParameters[4].D:G6}";
                    textBox中心y.Text = $"{hv_CameraParameters[5].D:G6}";
                    textBox图像宽.Text = $"{hv_CameraParameters[6].D}";
                    textBox图像高.Text = $"{hv_CameraParameters[7].D}";
                }
                else if (hv_CameraParameters.Length == 9)
                {
                    //ShowMessage($"像元宽:{hv_CameraParameters[3].D * 1e06},像元高:{hv_CameraParameters[4].D * 1e06},焦距:{hv_CameraParameters[1].D * 1000:0.0000},Kappa:{hv_CameraParameters[2].D:0.0000}," +
                    //    $"Cx:{hv_CameraParameters[5].D:0.00},Cy:{hv_CameraParameters[6].D:0.00},图像宽:{hv_CameraParameters[7].D},图像高:{hv_CameraParameters[8].D},");

                    textBox像元宽.Text = $"{hv_CameraParameters[3].D * 1e06:G6}";
                    textBox像元高.Text = $"{hv_CameraParameters[4].D * 1e06:G6}";
                    textBox焦距.Text = $"{hv_CameraParameters[1].D * 1000:G6}";
                    textBoxKappa.Text = $"{hv_CameraParameters[2].D:G6}";
                    textBox中心x.Text = $"{hv_CameraParameters[5].D:G6}";
                    textBox中心y.Text = $"{hv_CameraParameters[6].D:G6}";
                    textBox图像宽.Text = $"{hv_CameraParameters[7].D}";
                    textBox图像高.Text = $"{hv_CameraParameters[8].D}";
                }
            }
        }
        private void ClearCameraParameters()
        {
            textBox像元宽.Text = "";
            textBox像元高.Text = "";
            textBox焦距.Text = "";
            textBoxKappa.Text = "";
            textBox中心x.Text = "";
            textBox中心y.Text = "";
            textBox图像宽.Text = "";
            textBox图像高.Text = "";
        }

        private void button标定_Click(object sender, EventArgs e)
        {
            if (Images.Count > 0)
            {
                try
                {
                    HTuple hv_TmpCtrl_FindCalObjParNames = new HTuple();
                    hv_TmpCtrl_FindCalObjParNames[0] = "gap_tolerance";
                    hv_TmpCtrl_FindCalObjParNames[1] = "alpha";
                    hv_TmpCtrl_FindCalObjParNames[2] = "skip_find_caltab";
                    HTuple hv_TmpCtrl_FindCalObjParValues = new HTuple();
                    hv_TmpCtrl_FindCalObjParValues[0] = 1;
                    hv_TmpCtrl_FindCalObjParValues[1] = 1;
                    hv_TmpCtrl_FindCalObjParValues[2] = "false";

                    HTuple hv_CalibHandle = null;
                    int id = 0;
                    foreach (string item in Images.Keys)
                    {
                        if (hv_CalibHandle == null)
                        {
                            HOperatorSet.GetImageSize(Images[item], out HTuple width, out HTuple height);
                            hv_CalibHandle = GetCalibHandle(width, height);
                        }
                        try
                        {
                            HOperatorSet.FindCalibObject(Images[item], hv_CalibHandle, 0, 0, id, hv_TmpCtrl_FindCalObjParNames, hv_TmpCtrl_FindCalObjParValues);
                            id++;
                        }
                        catch (Exception ex)
                        {
                            ShowMessage($"图片\"{item}\"识别失败：" + ex.Message, Color.Red);
                        }
                    }

                    HOperatorSet.CalibrateCameras(hv_CalibHandle, out HTuple hv_TmpCtrl_Errors);
                    ShowMessage("误差：" + hv_TmpCtrl_Errors.D);

                    hv_CameraParameters = null;
                    ClearCameraParameters();
                    HOperatorSet.GetCalibData(hv_CalibHandle, "camera", 0, "params", out hv_CameraParameters);
                    ShowCameraParameters();
                }
                catch (Exception ex)
                {
                    ShowMessage(ex.Message, Color.Red);
                }
            }
        }

        private void button加载内参_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "请选择要加载的文件";
            openFileDialog.Filter = "CamParam(*.cal)|*.cal";
            if (DialogResult.OK == openFileDialog.ShowDialog())
            {
                try
                {
                    HOperatorSet.ReadCamPar(openFileDialog.FileName, out hv_CameraParameters);
                    ShowCameraParameters();
                }
                catch (Exception ex)
                {
                    ShowMessage($"加载内参{openFileDialog.FileName}失败：" + ex.Message, Color.Red);
                }
            }
            openFileDialog.Dispose();
        }

        static public int WriteCamPara(string filePath, HTuple para)
        {
            string[] info = new string[8];
            info[0] = $"Focus {para[1].D}";
            info[1] = $"Kappa {para[2].D}";
            info[2] = $"Sx {para[3].D}";
            info[3] = $"Sy {para[4].D}";

            info[4] = $"Cx {para[5].D}";
            info[5] = $"Cy {para[6].D}";
            info[6] = $"ImageWidth {para[7].I}";
            info[7] = $"ImageHeight {para[8].I}";

            File.WriteAllLines(filePath, info);
            return 0;

        }
        private void button保存内参_Click(object sender, EventArgs e)
        {
            if (hv_CameraParameters != null)
            {
                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Title = "选择要保存的位置";
                sfd.Filter = "CamParam(*.cal)|*.cal";
                sfd.FileName = "camparam.cal";
                

                if (DialogResult.OK == sfd.ShowDialog())
                {
                    try
                    {
                        string path = sfd.FileName;
                        HOperatorSet.WriteCamPar(hv_CameraParameters, path);
                        //WriteCamPara(path, hv_CameraParameters);
                        ShowMessage("保存内参成功");
                    }
                    catch (Exception ex)
                    {
                        ShowMessage(ex.Message, Color.Red);
                    }
                    sfd.FileName = sfd.FileName.Replace(".cal", ".dat");
                    try
                    {
                        string path = sfd.FileName;
                        //HOperatorSet.WriteCamPar(hv_CameraParameters, path);
                        WriteCamPara(path, hv_CameraParameters);
                        ShowMessage("保存内参成功");
                    }
                    catch (Exception ex)
                    {
                        ShowMessage(ex.Message, Color.Red);
                    }
                }


                sfd.Dispose();
            }
        }

        HObject ho_原位图像 = null;
        private void button浏览原位图像_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "请选择要加载的图片";
            openFileDialog.Filter = "PNG(*.png)|*.png|Bitmap(*.bmp)|*.bmp|Tiff(*.tif)|*.tif|JPEG(*.jpg)|*.jpg|所有文件(*.*)|*.*";
            if (DialogResult.OK == openFileDialog.ShowDialog())
            {
                try
                {
                    HOperatorSet.ReadImage(out HObject ho_Image, openFileDialog.FileName);
                    ho_原位图像 = ho_Image;
                    textBox原位图像名称路径.Text = openFileDialog.FileName;
                }
                catch (Exception ex)
                {
                    ShowMessage($"加载{openFileDialog.FileName}失败：" + ex.Message, Color.Red);
                }
            }
            openFileDialog.Dispose();
        }

        HTuple hv_Pose = null;
        private void button识别_Click(object sender, EventArgs e)
        {
            try
            {
                if (ho_原位图像 == null || hv_CameraParameters == null)
                {
                    return;
                }

                ShowImage(ho_原位图像);
                hv_Pose = null;
                ClearPose();

                HTuple hv_StartParameters = new HTuple();
                if (hv_CameraParameters.Length == 8)
                {
                    hv_StartParameters = hv_CameraParameters;
                }
                else if (hv_CameraParameters.Length == 9)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        hv_StartParameters[i] = hv_CameraParameters[i + 1];
                    }
                }
                else
                {
                    return;
                }
                HOperatorSet.CreateCalibData("calibration_object", 1, 1, out HTuple hv_CalibHandle);
                HOperatorSet.SetCalibDataCamParam(hv_CalibHandle, 0, "area_scan_division", hv_StartParameters);
                try
                {
                    HOperatorSet.SetCalibDataCalibObject(hv_CalibHandle, 0, textBox描述文件路径.Text);
                }
                catch (Exception ex)
                {
                    throw new Exception("描述文件异常：" + ex.Message);
                }

                HTuple hv_TmpCtrl_FindCalObjParNames = new HTuple();
                hv_TmpCtrl_FindCalObjParNames[0] = "gap_tolerance";
                hv_TmpCtrl_FindCalObjParNames[1] = "alpha";
                hv_TmpCtrl_FindCalObjParNames[2] = "skip_find_caltab";
                HTuple hv_TmpCtrl_FindCalObjParValues = new HTuple();
                hv_TmpCtrl_FindCalObjParValues[0] = 1;
                hv_TmpCtrl_FindCalObjParValues[1] = 1;
                hv_TmpCtrl_FindCalObjParValues[2] = "false";
                HOperatorSet.FindCalibObject(ho_原位图像, hv_CalibHandle, 0, 0, 0, hv_TmpCtrl_FindCalObjParNames, hv_TmpCtrl_FindCalObjParValues);
                HOperatorSet.GetCalibDataObservPoints(hv_CalibHandle, 0, 0, 0, out HTuple hv_TmpCtrl_MarkRows, out HTuple hv_TmpCtrl_MarkColumns, out HTuple hv_TmpCtrl_Ind, out HTuple hv_CameraPose);

                HOperatorSet.ImagePointsToWorldPlane(hv_CameraParameters, hv_CameraPose, hv_TmpCtrl_MarkRows, hv_TmpCtrl_MarkColumns, "m", out HTuple hTupleX, out HTuple hTupleY);

                HOperatorSet.SetOriginPose(hv_CameraPose, 0, 0, (double)(numericUpDown板厚.Value / 1000), out hv_Pose);
                ShowPose(hv_Pose);
                HOperatorSet.GenCrossContourXld(out HObject ho_Cross, hv_TmpCtrl_MarkRows, hv_TmpCtrl_MarkColumns, 16, 0.785398);
                int m_index = hv_TmpCtrl_MarkRows.Length / 2;
                int x_index = m_index + (int)Math.Sqrt(hv_TmpCtrl_MarkRows.Length) / 2;
                int y_index = hv_TmpCtrl_MarkRows.Length - (int)Math.Sqrt(hv_TmpCtrl_MarkRows.Length) / 2 - 1;
                HOperatorSet.GenContourPolygonXld(out HObject xline, new HTuple(hv_TmpCtrl_MarkRows[m_index].D, hv_TmpCtrl_MarkRows[x_index].D), new HTuple(hv_TmpCtrl_MarkColumns[m_index].D, hv_TmpCtrl_MarkColumns[x_index].D));
                HOperatorSet.GenContourPolygonXld(out HObject yline, new HTuple(hv_TmpCtrl_MarkRows[m_index].D, hv_TmpCtrl_MarkRows[y_index].D), new HTuple(hv_TmpCtrl_MarkColumns[m_index].D, hv_TmpCtrl_MarkColumns[y_index].D));

                HOperatorSet.SetColored(hv_WindowHandle, 12);
                ShowHObject(ho_Cross);
                HOperatorSet.SetColor(hv_WindowHandle, "red");
                ShowHObject(xline);
                HOperatorSet.SetTposition(hv_WindowHandle, hv_TmpCtrl_MarkRows[x_index], hv_TmpCtrl_MarkColumns[x_index]);
                HOperatorSet.WriteString(hv_WindowHandle, "X");
                HOperatorSet.SetColor(hv_WindowHandle, "green");
                ShowHObject(yline);
                HOperatorSet.SetTposition(hv_WindowHandle, hv_TmpCtrl_MarkRows[y_index], hv_TmpCtrl_MarkColumns[y_index]);
                HOperatorSet.WriteString(hv_WindowHandle, "Y");
            }
            catch (Exception ex)
            {
                ShowMessage(ex.Message, Color.Red);
            }
        }

        private void ShowPose(HTuple hv_Pose)
        {
            textBoxX.Text = $"{hv_Pose[0].D * 1000:G6}";
            textBoxY.Text = $"{hv_Pose[1].D * 1000:G6}";
            textBoxZ.Text = $"{hv_Pose[2].D * 1000:G6}";
            textBoxRX.Text = $"{hv_Pose[3].D:G6}";
            textBoxRY.Text = $"{hv_Pose[4].D:G6}";
            textBoxRZ.Text = $"{hv_Pose[5].D:G6}";
        }
        private void ClearPose()
        {
            textBoxX.Text = "";
            textBoxY.Text = "";
            textBoxZ.Text = "";
            textBoxRX.Text = "";
            textBoxRY.Text = "";
            textBoxRZ.Text = "";
        }

        private void button保存外参_Click(object sender, EventArgs e)
        {
            if (hv_Pose != null)
            {
                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Title = "选择要保存的位置";
                sfd.Filter = "LightInCam(*.dat)|*.dat";
                if (DialogResult.OK == sfd.ShowDialog())
                {
                    try
                    {
                        string path = sfd.FileName;
                        HOperatorSet.WritePose(hv_Pose, path);
                        ShowMessage("保存外参成功");
                    }
                    catch (Exception ex)
                    {
                        ShowMessage(ex.Message, Color.Red);
                    }
                }
                sfd.Dispose();
            }
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            cam.SetLine1Inverter(checkBox1.Checked);
        }
    }
}
