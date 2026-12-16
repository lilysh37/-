namespace Kipia
{
    partial class DeviceForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.Label lblCategory;
        private System.Windows.Forms.Label lblVariantInfo;
        private System.Windows.Forms.Label lblInstanceCaption;
        private System.Windows.Forms.ComboBox cmbInstance;
        private System.Windows.Forms.Label lblInstanceInfo;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnBack;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblName = new System.Windows.Forms.Label();
            this.lblCategory = new System.Windows.Forms.Label();
            this.lblVariantInfo = new System.Windows.Forms.Label();
            this.lblInstanceCaption = new System.Windows.Forms.Label();
            this.cmbInstance = new System.Windows.Forms.ComboBox();
            this.lblInstanceInfo = new System.Windows.Forms.Label();
            this.btnAdd = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lblName
            // 
            this.lblName.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold);
            this.lblName.Location = new System.Drawing.Point(15, 15);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(530, 30);
            this.lblName.TabIndex = 1;
            // 
            // lblCategory
            // 
            this.lblCategory.Location = new System.Drawing.Point(15, 50);
            this.lblCategory.Name = "lblCategory";
            this.lblCategory.Size = new System.Drawing.Size(530, 20);
            this.lblCategory.TabIndex = 2;
            // 
            // lblVariantInfo
            // 
            this.lblVariantInfo.Location = new System.Drawing.Point(15, 75);
            this.lblVariantInfo.Name = "lblVariantInfo";
            this.lblVariantInfo.Size = new System.Drawing.Size(530, 40);
            this.lblVariantInfo.TabIndex = 3;
            // 
            // lblInstanceCaption
            // 
            this.lblInstanceCaption.AutoSize = true;
            this.lblInstanceCaption.Location = new System.Drawing.Point(15, 125);
            this.lblInstanceCaption.Name = "lblInstanceCaption";
            this.lblInstanceCaption.Size = new System.Drawing.Size(95, 21);
            this.lblInstanceCaption.TabIndex = 6;
            this.lblInstanceCaption.Text = "Экземпляр:";
            // 
            // cmbInstance
            // 
            this.cmbInstance.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbInstance.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbInstance.Location = new System.Drawing.Point(150, 122);
            this.cmbInstance.Name = "cmbInstance";
            this.cmbInstance.Size = new System.Drawing.Size(395, 29);
            this.cmbInstance.TabIndex = 7;
            this.cmbInstance.SelectedIndexChanged += new System.EventHandler(this.cmbInstance_SelectedIndexChanged);
            this.cmbInstance.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.cmbInstance_DrawItem);
            // 
            // lblInstanceInfo
            // 
            this.lblInstanceInfo.Location = new System.Drawing.Point(15, 165);
            this.lblInstanceInfo.Name = "lblInstanceInfo";
            this.lblInstanceInfo.Size = new System.Drawing.Size(530, 100);
            this.lblInstanceInfo.TabIndex = 8;
            // 
            // btnAdd
            // 
            this.btnAdd.BackColor = System.Drawing.Color.FromArgb(112, 178, 175);
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.ForeColor = System.Drawing.Color.White;
            this.btnAdd.Location = new System.Drawing.Point(15, 280);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(130, 30);
            this.btnAdd.TabIndex = 9;
            this.btnAdd.Text = "В заявку";
            this.btnAdd.UseVisualStyleBackColor = false;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // btnBack
            // 
            this.btnBack.BackColor = System.Drawing.Color.FromArgb(210, 246, 231);
            this.btnBack.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBack.Location = new System.Drawing.Point(160, 280);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(130, 30);
            this.btnBack.TabIndex = 10;
            this.btnBack.Text = "Назад";
            this.btnBack.UseVisualStyleBackColor = false;
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // DeviceForm
            // 
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(560, 330);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.lblInstanceInfo);
            this.Controls.Add(this.cmbInstance);
            this.Controls.Add(this.lblInstanceCaption);
            this.Controls.Add(this.lblVariantInfo);
            this.Controls.Add(this.lblCategory);
            this.Controls.Add(this.lblName);
            this.Font = new System.Drawing.Font("Calibri", 10F);
            this.Name = "DeviceForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "КИПиА — Экземпляр прибора";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}