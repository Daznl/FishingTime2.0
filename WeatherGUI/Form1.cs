using ExCSS;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WeatherGUI
{
    public partial class Form1 : Form
    {
        private readonly BOMfunctions _bomFunctions;


        public Form1()
        {
            InitializeComponent();

            textBoxMaxWind.Text = Properties.Settings.Default.MaxWind;
            textBoxMaxSeas.Text = Properties.Settings.Default.MaxSeas;
            textBoxMaxSwell.Text = Properties.Settings.Default.MaxSwell;

            _bomFunctions = new BOMfunctions(textBoxRegionForecast,
                                             textBoxRegionName,
                                             textBoxMaxWind,
                                             textBoxMaxSeas,
                                             textBoxMaxSwell);

            // Build asset paths
            var assetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            var svgPath = Path.Combine(assetsPath, "BOMRegions.svg");
            var mapPath = Path.Combine(assetsPath, "RegionMap.json");


            //Fire and Forget async call to display the SVG map with BOM regions
            _ = _bomFunctions.DisplayBomRegionsAsync(panelSvg,
                                                     svgPath,
                                                     mapPath);

        }

        private void btnNextDay_Click(object sender, EventArgs e)
        {
            _bomFunctions.NextDay();
        }

        private void btnPrevDay_Click(object sender, EventArgs e)
        {
            _bomFunctions.PreviousDay();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _bomFunctions.Dispose(); // disposes the renderer
            base.OnFormClosed(e);
        }

        private void btnSaveThresholds_Click(object sender, EventArgs e)
        {
            // Save values into user settings
            Properties.Settings.Default.MaxWind = textBoxMaxWind.Text;
            Properties.Settings.Default.MaxSeas = textBoxMaxSeas.Text;
            Properties.Settings.Default.MaxSwell = textBoxMaxSwell.Text;

            // Save them to disk
            Properties.Settings.Default.Save();

            _bomFunctions.RecomputeFishingConditionsAndRepaint();
        }
    }

    public class DayInfo
    {
        public string Weather { get; set; } = string.Empty;
        public string Tides { get; set; } = string.Empty;
        public string Swell { get; set; } = string.Empty;
        public string Wind { get; set; } = string.Empty;
        public List<WindData> WindMinima { get; set; } = new();
        public string Rainfall { get; set; } = string.Empty;
        public string RainfallProbability { get; set; } = string.Empty;
        public bool IsGoodForFishing { get; set; } = true;
    }

    public class WindData
    {
        public DateTime Time { get; set; }
        public double Speed { get; set; }
        public double AverageWindChangeAroundMinima { get; set; } = 0.0;
    }

}