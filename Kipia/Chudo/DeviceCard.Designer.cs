namespace Kipia
{
    partial class DeviceCard
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel pnlRoot;
        private System.Windows.Forms.Label lblInfo;
        private System.Windows.Forms.Label lblStatus;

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
            this.pnlRoot = new System.Windows.Forms.Panel();
            this.lblInfo = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.pnlRoot.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlRoot
            // 
            this.pnlRoot.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlRoot.Controls.Add(this.lblStatus);
            this.pnlRoot.Controls.Add(this.lblInfo);
            this.pnlRoot.Cursor = System.Windows.Forms.Cursors.Hand;
            this.pnlRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlRoot.Location = new System.Drawing.Point(0, 0);
            this.pnlRoot.Name = "pnlRoot";
            this.pnlRoot.Size = new System.Drawing.Size(880, 90);
            this.pnlRoot.TabIndex = 0;
            this.pnlRoot.Click += new System.EventHandler(this.Card_Click);
            // 
            // lblInfo
            // 
            this.lblInfo.BackColor = System.Drawing.Color.Transparent;
            this.lblInfo.Location = new System.Drawing.Point(10, 8);
            this.lblInfo.Name = "lblInfo";
            this.lblInfo.Size = new System.Drawing.Size(640, 75);
            this.lblInfo.TabIndex = 1;
            this.lblInfo.Click += new System.EventHandler(this.Card_Click);
            // 
            // lblStatus
            // 
            this.lblStatus.BackColor = System.Drawing.Color.Transparent;
            this.lblStatus.Location = new System.Drawing.Point(660, 8);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(210, 75);
            this.lblStatus.TabIndex = 2;
            this.lblStatus.TextAlign = System.Drawing.ContentAlignment.TopRight;
            this.lblStatus.Click += new System.EventHandler(this.Card_Click);
            // 
            // DeviceCard
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.pnlRoot);
            this.Font = new System.Drawing.Font("Calibri", 10F);
            this.Name = "DeviceCard";
            this.Size = new System.Drawing.Size(880, 90);
            this.pnlRoot.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}