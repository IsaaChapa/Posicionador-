namespace Control_GTEM_Completo
{
    partial class GPIBSelect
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
            labelGenerador = new Label();
            cmbGenerador = new ComboBox();
            cmbAnalizador = new ComboBox();
            labelAnalizador = new Label();
            btnAceptar = new Button();
            SuspendLayout();
            // 
            // labelGenerador
            // 
            labelGenerador.AutoSize = true;
            labelGenerador.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            labelGenerador.ForeColor = SystemColors.ButtonHighlight;
            labelGenerador.Location = new Point(12, 31);
            labelGenerador.Name = "labelGenerador";
            labelGenerador.Size = new Size(191, 23);
            labelGenerador.TabIndex = 0;
            labelGenerador.Text = "Seleccione el Generador: ";
            // 
            // cmbGenerador
            // 
            cmbGenerador.FormattingEnabled = true;
            cmbGenerador.Location = new Point(12, 66);
            cmbGenerador.Name = "cmbGenerador";
            cmbGenerador.Size = new Size(512, 23);
            cmbGenerador.TabIndex = 1;
            // 
            // cmbAnalizador
            // 
            cmbAnalizador.FormattingEnabled = true;
            cmbAnalizador.Location = new Point(12, 145);
            cmbAnalizador.Name = "cmbAnalizador";
            cmbAnalizador.Size = new Size(512, 23);
            cmbAnalizador.TabIndex = 3;
            // 
            // labelAnalizador
            // 
            labelAnalizador.AutoSize = true;
            labelAnalizador.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            labelAnalizador.ForeColor = SystemColors.ButtonHighlight;
            labelAnalizador.Location = new Point(12, 110);
            labelAnalizador.Name = "labelAnalizador";
            labelAnalizador.Size = new Size(189, 23);
            labelAnalizador.TabIndex = 2;
            labelAnalizador.Text = "Seleccione el Analizador: ";
            // 
            // btnAceptar
            // 
            btnAceptar.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnAceptar.Location = new Point(185, 174);
            btnAceptar.Name = "btnAceptar";
            btnAceptar.Size = new Size(190, 45);
            btnAceptar.TabIndex = 4;
            btnAceptar.Text = "Aceptar";
            btnAceptar.UseVisualStyleBackColor = true;
            btnAceptar.Click += btnAceptar_Click;
            // 
            // GPIBSelect
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.SlateBlue;
            ClientSize = new Size(536, 231);
            Controls.Add(btnAceptar);
            Controls.Add(cmbAnalizador);
            Controls.Add(labelAnalizador);
            Controls.Add(cmbGenerador);
            Controls.Add(labelGenerador);
            MaximizeBox = false;
            MdiChildrenMinimizedAnchorBottom = false;
            Name = "GPIBSelect";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Seleccionar GPIB";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label labelGenerador;
        private ComboBox cmbGenerador;
        private ComboBox cmbAnalizador;
        private Label labelAnalizador;
        private Button btnAceptar;
    }
}