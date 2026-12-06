using System;
using System.Collections.Generic;
using System.Windows.Forms;
using static Control_GTEM_Completo.Form1;

namespace Control_GTEM_Completo
{
    public partial class GPIBSelect : Form
    {
        
        public GeneradorRF GeneradorElegido { get; private set; }
        public AnalizadorRF AnalizadorElegido { get; private set; }

        public GPIBSelect(List<InstrumentoInfo> instrumentos)
        {
            InitializeComponent();

            cmbGenerador.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAnalizador.DropDownStyle = ComboBoxStyle.DropDownList;

            foreach (var equipo in instrumentos)
            {
                cmbGenerador.Items.Add(equipo);
                cmbAnalizador.Items.Add(equipo);
            }

            if (cmbGenerador.Items.Count > 0)
            {
                cmbGenerador.SelectedIndex = 0;
                cmbAnalizador.SelectedIndex = cmbAnalizador.Items.Count > 1 ? 1 : 0;
            }
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (cmbGenerador.SelectedItem == null || cmbAnalizador.SelectedItem == null)
            {
                MessageBox.Show("Debes seleccionar un instrumento para cada rol.",
                                "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

        
            var genInfo = (InstrumentoInfo)cmbGenerador.SelectedItem;
            var anaInfo = (InstrumentoInfo)cmbAnalizador.SelectedItem;

            if (genInfo.Direccion == anaInfo.Direccion)
            {
                MessageBox.Show("No puedes asignar el mismo instrumento GPIB como Generador y Analizador al mismo tiempo.",
                                "Conflicto de Selección", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

           
            GeneradorElegido = new GeneradorRF
            {
                Direccion = genInfo.Direccion,
                NombreIDN = genInfo.NombreIDN
            };

            AnalizadorElegido = new AnalizadorRF
            {
                Direccion = anaInfo.Direccion,
                NombreIDN = anaInfo.NombreIDN
            };

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}