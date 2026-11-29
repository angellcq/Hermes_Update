namespace HermesInstaller.Ui
{
    partial class CliToolPanel
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.TableLayoutPanel _root;
        private System.Windows.Forms.FlowLayoutPanel _header;
        private System.Windows.Forms.Label _lblToolTitle;
        private System.Windows.Forms.Label _lblPkg;
        private System.Windows.Forms.FlowLayoutPanel _buttons;
        private System.Windows.Forms.Button _btnDetect;
        private System.Windows.Forms.Button _btnInstall;
        private System.Windows.Forms.Button _btnUpdate;
        private System.Windows.Forms.CheckBox _chkProxy;
        private System.Windows.Forms.Label _lblState;
        private System.Windows.Forms.Label _lblProgress;
        private System.Windows.Forms.RichTextBox _rtbLog;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this._root = new System.Windows.Forms.TableLayoutPanel();
            this._header = new System.Windows.Forms.FlowLayoutPanel();
            this._lblToolTitle = new System.Windows.Forms.Label();
            this._lblPkg = new System.Windows.Forms.Label();
            this._buttons = new System.Windows.Forms.FlowLayoutPanel();
            this._btnDetect = new System.Windows.Forms.Button();
            this._btnInstall = new System.Windows.Forms.Button();
            this._btnUpdate = new System.Windows.Forms.Button();
            this._chkProxy = new System.Windows.Forms.CheckBox();
            this._lblState = new System.Windows.Forms.Label();
            this._lblProgress = new System.Windows.Forms.Label();
            this._rtbLog = new System.Windows.Forms.RichTextBox();
            this._root.SuspendLayout();
            this._header.SuspendLayout();
            this._buttons.SuspendLayout();
            this.SuspendLayout();
            //
            // _root
            //
            this._root.ColumnCount = 1;
            this._root.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._root.Controls.Add(this._header, 0, 0);
            this._root.Controls.Add(this._buttons, 0, 1);
            this._root.Controls.Add(this._lblProgress, 0, 2);
            this._root.Controls.Add(this._rtbLog, 0, 3);
            this._root.Dock = System.Windows.Forms.DockStyle.Fill;
            this._root.Location = new System.Drawing.Point(3, 3);
            this._root.Margin = new System.Windows.Forms.Padding(0);
            this._root.Name = "_root";
            this._root.RowCount = 4;
            this._root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this._root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this._root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this._root.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._root.Size = new System.Drawing.Size(1186, 825);
            this._root.TabIndex = 0;
            //
            // _header
            //
            this._header.Controls.Add(this._lblToolTitle);
            this._header.Controls.Add(this._lblPkg);
            this._header.Dock = System.Windows.Forms.DockStyle.Fill;
            this._header.Location = new System.Drawing.Point(0, 0);
            this._header.Margin = new System.Windows.Forms.Padding(0);
            this._header.Name = "_header";
            this._header.Size = new System.Drawing.Size(1186, 44);
            this._header.TabIndex = 0;
            //
            // _lblToolTitle
            //
            this._lblToolTitle.AutoSize = true;
            this._lblToolTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 12F, System.Drawing.FontStyle.Bold);
            this._lblToolTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(217)))), ((int)(((byte)(119)))), ((int)(((byte)(6)))));
            this._lblToolTitle.Location = new System.Drawing.Point(3, 8);
            this._lblToolTitle.Margin = new System.Windows.Forms.Padding(3, 6, 3, 0);
            this._lblToolTitle.Name = "_lblToolTitle";
            this._lblToolTitle.Size = new System.Drawing.Size(163, 28);
            this._lblToolTitle.TabIndex = 0;
            this._lblToolTitle.Text = "工具名";
            //
            // _lblPkg
            //
            this._lblPkg.AutoSize = true;
            this._lblPkg.ForeColor = System.Drawing.Color.DimGray;
            this._lblPkg.Location = new System.Drawing.Point(176, 14);
            this._lblPkg.Margin = new System.Windows.Forms.Padding(6, 12, 3, 0);
            this._lblPkg.Name = "_lblPkg";
            this._lblPkg.Size = new System.Drawing.Size(300, 17);
            this._lblPkg.TabIndex = 1;
            this._lblPkg.Text = "npm 包: - · 命令: -";
            //
            // _buttons
            //
            this._buttons.Controls.Add(this._btnDetect);
            this._buttons.Controls.Add(this._btnInstall);
            this._buttons.Controls.Add(this._btnUpdate);
            this._buttons.Controls.Add(this._chkProxy);
            this._buttons.Controls.Add(this._lblState);
            this._buttons.Dock = System.Windows.Forms.DockStyle.Fill;
            this._buttons.Location = new System.Drawing.Point(0, 44);
            this._buttons.Margin = new System.Windows.Forms.Padding(0);
            this._buttons.Name = "_buttons";
            this._buttons.Size = new System.Drawing.Size(1186, 34);
            this._buttons.TabIndex = 1;
            //
            // _btnDetect
            //
            this._btnDetect.AutoSize = true;
            this._btnDetect.Location = new System.Drawing.Point(3, 3);
            this._btnDetect.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this._btnDetect.Name = "_btnDetect";
            this._btnDetect.Size = new System.Drawing.Size(75, 30);
            this._btnDetect.TabIndex = 0;
            this._btnDetect.Text = "检测";
            this._btnDetect.UseVisualStyleBackColor = true;
            //
            // _btnInstall
            //
            this._btnInstall.AutoSize = true;
            this._btnInstall.Location = new System.Drawing.Point(84, 3);
            this._btnInstall.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this._btnInstall.Name = "_btnInstall";
            this._btnInstall.Size = new System.Drawing.Size(75, 30);
            this._btnInstall.TabIndex = 1;
            this._btnInstall.Text = "安装";
            this._btnInstall.UseVisualStyleBackColor = true;
            //
            // _btnUpdate
            //
            this._btnUpdate.AutoSize = true;
            this._btnUpdate.Location = new System.Drawing.Point(165, 3);
            this._btnUpdate.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this._btnUpdate.Name = "_btnUpdate";
            this._btnUpdate.Size = new System.Drawing.Size(75, 30);
            this._btnUpdate.TabIndex = 2;
            this._btnUpdate.Text = "更新";
            this._btnUpdate.UseVisualStyleBackColor = true;
            //
            // _chkProxy
            //
            this._chkProxy.AutoSize = true;
            this._chkProxy.Location = new System.Drawing.Point(252, 6);
            this._chkProxy.Margin = new System.Windows.Forms.Padding(12, 5, 3, 2);
            this._chkProxy.Name = "_chkProxy";
            this._chkProxy.Size = new System.Drawing.Size(93, 21);
            this._chkProxy.TabIndex = 3;
            this._chkProxy.Text = "SSH 代理";
            this._chkProxy.UseVisualStyleBackColor = true;
            //
            // _lblState
            //
            this._lblState.AutoSize = true;
            this._lblState.ForeColor = System.Drawing.Color.DimGray;
            this._lblState.Location = new System.Drawing.Point(357, 8);
            this._lblState.Margin = new System.Windows.Forms.Padding(12, 4, 3, 0);
            this._lblState.Name = "_lblState";
            this._lblState.Size = new System.Drawing.Size(150, 17);
            this._lblState.TabIndex = 4;
            this._lblState.Text = "状态: 未检测（点「检测」）";
            //
            // _lblProgress
            //
            this._lblProgress.Dock = System.Windows.Forms.DockStyle.Fill;
            this._lblProgress.ForeColor = System.Drawing.Color.DimGray;
            this._lblProgress.Location = new System.Drawing.Point(3, 78);
            this._lblProgress.Name = "_lblProgress";
            this._lblProgress.Size = new System.Drawing.Size(1180, 18);
            this._lblProgress.TabIndex = 2;
            this._lblProgress.Text = "";
            this._lblProgress.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // _rtbLog
            //
            this._rtbLog.BackColor = System.Drawing.Color.White;
            this._rtbLog.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._rtbLog.DetectUrls = false;
            this._rtbLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rtbLog.Font = new System.Drawing.Font("Consolas", 9F);
            this._rtbLog.Location = new System.Drawing.Point(3, 102);
            this._rtbLog.Name = "_rtbLog";
            this._rtbLog.ReadOnly = true;
            this._rtbLog.Size = new System.Drawing.Size(1180, 720);
            this._rtbLog.TabIndex = 3;
            this._rtbLog.Text = "";
            this._rtbLog.WordWrap = false;
            //
            // CliToolPanel
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this._root);
            this.Margin = new System.Windows.Forms.Padding(0);
            this.Name = "CliToolPanel";
            this.Size = new System.Drawing.Size(1186, 825);
            this._root.ResumeLayout(false);
            this._header.ResumeLayout(false);
            this._header.PerformLayout();
            this._buttons.ResumeLayout(false);
            this._buttons.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
