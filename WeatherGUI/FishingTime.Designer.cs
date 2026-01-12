using System.Windows.Forms;   // <— required
using System.Drawing;         // <— if you use Point/Size/Font/etc.

namespace WeatherGUI
{
    partial class FishingTime
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            textBoxRegionForecast = new TextBox();
            textBoxMaxWind = new TextBox();
            textBoxMaxSeas = new TextBox();
            textBoxMaxSwell = new TextBox();
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            label4 = new Label();
            panelSvg = new Panel();
            textBoxRegionName = new TextBox();
            btnSaveThresholds = new Button();
            btnPrevDay = new Button();
            btnNextDay = new Button();
            SuspendLayout();
            // 
            // textBoxRegionForecast
            // 
            textBoxRegionForecast.Location = new Point(395, 47);
            textBoxRegionForecast.Multiline = true;
            textBoxRegionForecast.Name = "textBoxRegionForecast";
            textBoxRegionForecast.ScrollBars = ScrollBars.Vertical;
            textBoxRegionForecast.Size = new Size(293, 347);
            textBoxRegionForecast.TabIndex = 6;
            // 
            // textBoxMaxWind
            // 
            textBoxMaxWind.Location = new Point(706, 92);
            textBoxMaxWind.Name = "textBoxMaxWind";
            textBoxMaxWind.Size = new Size(100, 23);
            textBoxMaxWind.TabIndex = 8;
            textBoxMaxWind.Text = "25";
            // 
            // textBoxMaxSeas
            // 
            textBoxMaxSeas.Location = new Point(706, 139);
            textBoxMaxSeas.Name = "textBoxMaxSeas";
            textBoxMaxSeas.Size = new Size(100, 23);
            textBoxMaxSeas.TabIndex = 9;
            textBoxMaxSeas.Text = "3";
            // 
            // textBoxMaxSwell
            // 
            textBoxMaxSwell.Location = new Point(706, 189);
            textBoxMaxSwell.Name = "textBoxMaxSwell";
            textBoxMaxSwell.Size = new Size(100, 23);
            textBoxMaxSwell.TabIndex = 10;
            textBoxMaxSwell.Text = "4";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(706, 74);
            label1.Name = "label1";
            label1.Size = new Size(110, 15);
            label1.TabIndex = 11;
            label1.Text = "Wind Speed (knots)";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(706, 121);
            label2.Name = "label2";
            label2.Size = new Size(77, 15);
            label2.TabIndex = 12;
            label2.Text = "Seas (meters)";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(706, 171);
            label3.Name = "label3";
            label3.Size = new Size(86, 15);
            label3.TabIndex = 13;
            label3.Text = "Swells (meters)";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(707, 50);
            label4.Name = "label4";
            label4.Size = new Size(143, 15);
            label4.TabIndex = 14;
            label4.Text = "Maximum Allowed Values";
            // 
            // panelSvg
            // 
            panelSvg.Location = new Point(22, 12);
            panelSvg.Name = "panelSvg";
            panelSvg.Size = new Size(367, 382);
            panelSvg.TabIndex = 18;
            // 
            // textBoxRegionName
            // 
            textBoxRegionName.Location = new Point(476, 17);
            textBoxRegionName.Name = "textBoxRegionName";
            textBoxRegionName.Size = new Size(131, 23);
            textBoxRegionName.TabIndex = 20;
            // 
            // btnSaveThresholds
            // 
            btnSaveThresholds.Location = new Point(707, 230);
            btnSaveThresholds.Name = "btnSaveThresholds";
            btnSaveThresholds.Size = new Size(75, 23);
            btnSaveThresholds.TabIndex = 21;
            btnSaveThresholds.Text = "Save Values";
            btnSaveThresholds.UseVisualStyleBackColor = true;
            btnSaveThresholds.Click += btnSaveThresholds_Click;
            // 
            // btnPrevDay
            // 
            btnPrevDay.Location = new Point(395, 18);
            btnPrevDay.Name = "btnPrevDay";
            btnPrevDay.Size = new Size(75, 23);
            btnPrevDay.TabIndex = 22;
            btnPrevDay.Text = "Previous";
            btnPrevDay.UseVisualStyleBackColor = true;
            btnPrevDay.Click += btnPrevDay_Click;
            // 
            // btnNextDay
            // 
            btnNextDay.Location = new Point(613, 17);
            btnNextDay.Name = "btnNextDay";
            btnNextDay.Size = new Size(75, 23);
            btnNextDay.TabIndex = 23;
            btnNextDay.Text = "Next";
            btnNextDay.UseVisualStyleBackColor = true;
            btnNextDay.Click += btnNextDay_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(862, 425);
            Controls.Add(btnNextDay);
            Controls.Add(btnPrevDay);
            Controls.Add(btnSaveThresholds);
            Controls.Add(textBoxRegionName);
            Controls.Add(panelSvg);
            Controls.Add(label4);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(textBoxMaxSwell);
            Controls.Add(textBoxMaxSeas);
            Controls.Add(textBoxMaxWind);
            Controls.Add(textBoxRegionForecast);
            Name = "FishingTime";
            Text = "FishingTime";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private TextBox textBoxRegionForecast;
        private TextBox textBoxMaxWind;
        private TextBox textBoxMaxSeas;
        private TextBox textBoxMaxSwell;
        private Label label1;
        private Label label2;
        private Label label3;
        private Label label4;
        private Panel panelSvg;
        private TextBox textBoxRegionName;
        private Button btnSaveThresholds;
        private Button btnPrevDay;
        private Button btnNextDay;
    }
}