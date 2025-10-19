namespace gtasa_fixer
{
    partial class CreditsForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(CreditsForm));
            creditsGroupBox = new GroupBox();
            label1 = new Label();
            groupBox1 = new GroupBox();
            groupBox2 = new GroupBox();
            label3 = new Label();
            groupBox3 = new GroupBox();
            label2 = new Label();
            label4 = new Label();
            creditsGroupBox.SuspendLayout();
            groupBox1.SuspendLayout();
            groupBox2.SuspendLayout();
            groupBox3.SuspendLayout();
            SuspendLayout();
            // 
            // creditsGroupBox
            // 
            creditsGroupBox.Controls.Add(label1);
            creditsGroupBox.Location = new Point(12, 74);
            creditsGroupBox.Name = "creditsGroupBox";
            creditsGroupBox.Size = new Size(304, 351);
            creditsGroupBox.TabIndex = 0;
            creditsGroupBox.TabStop = false;
            creditsGroupBox.Text = "Libraries Credits";
            // 
            // label1
            // 
            label1.Location = new Point(6, 19);
            label1.Name = "label1";
            label1.Size = new Size(292, 217);
            label1.TabIndex = 0;
            label1.Text = "Essential libraries providing scripting, plugin, and mod loading functionality.\r\n\r\nCLEO library – Seemann, Deji\r\nMod Loader – Link2012";
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(label4);
            groupBox1.Location = new Point(322, 74);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(404, 351);
            groupBox1.TabIndex = 3;
            groupBox1.TabStop = false;
            groupBox1.Text = "Enhancement Credits";
            // 
            // groupBox2
            // 
            groupBox2.Controls.Add(label3);
            groupBox2.Location = new Point(732, 74);
            groupBox2.Name = "groupBox2";
            groupBox2.Size = new Size(433, 342);
            groupBox2.TabIndex = 4;
            groupBox2.TabStop = false;
            groupBox2.Text = "Mod Credits";
            // 
            // label3
            // 
            label3.Location = new Point(6, 19);
            label3.Name = "label3";
            label3.Size = new Size(435, 332);
            label3.TabIndex = 1;
            label3.Text = resources.GetString("label3.Text");
            // 
            // groupBox3
            // 
            groupBox3.Controls.Add(label2);
            groupBox3.Location = new Point(12, 12);
            groupBox3.Name = "groupBox3";
            groupBox3.Size = new Size(1138, 56);
            groupBox3.TabIndex = 1;
            groupBox3.TabStop = false;
            groupBox3.Text = "GTA San Andreas Fixer Credits";
            // 
            // label2
            // 
            label2.Location = new Point(6, 19);
            label2.Name = "label2";
            label2.Size = new Size(1126, 32);
            label2.TabIndex = 0;
            label2.Text = "Amir Aliu - designed and developed this application with a focus on preserving the original Grand Theft Auto: San Andreas experience while improving stability and compatibility";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(6, 19);
            label4.Name = "label4";
            label4.Size = new Size(384, 315);
            label4.TabIndex = 0;
            label4.Text = resources.GetString("label4.Text");
            // 
            // CreditsForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1162, 437);
            Controls.Add(groupBox3);
            Controls.Add(groupBox2);
            Controls.Add(groupBox1);
            Controls.Add(creditsGroupBox);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "CreditsForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Application & Mod Creator Credits";
            Load += CreditsForm_Load;
            creditsGroupBox.ResumeLayout(false);
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            groupBox2.ResumeLayout(false);
            groupBox3.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private GroupBox creditsGroupBox;
        private Label label1;
        private GroupBox groupBox1;
        private GroupBox groupBox2;
        private Label label3;
        private GroupBox groupBox3;
        private Label label2;
        private Label label4;
    }
}