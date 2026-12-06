namespace Control_GTEM_Completo
{
    partial class Form1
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
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            txtMovHorInicio = new TextBox();
            txtMovVerInicio = new TextBox();
            txtMovLinInicio = new TextBox();
            labelFrecCent = new Label();
            txtFrecCent = new TextBox();
            labelAmplitud = new Label();
            txtAmp = new TextBox();
            labelInicio = new Label();
            txtMovLinPasos = new TextBox();
            txtMovVerPasos = new TextBox();
            txtMovHorPasos = new TextBox();
            txtMovLinFinal = new TextBox();
            txtMovVerFinal = new TextBox();
            txtMovHorFinal = new TextBox();
            labelPasos = new Label();
            labelFinal = new Label();
            labelMovIndividual = new Label();
            txtMovLinInd = new TextBox();
            txtMovVerInd = new TextBox();
            txtMovHorInd = new TextBox();
            checkedMovimiento = new CheckedListBox();
            labelGradosHor = new Label();
            labelGradosVer = new Label();
            labelCentimetrosLin = new Label();
            btnIniciarBarrido = new Button();
            btnFijarReferencia = new Button();
            labelEquiposConectados = new Label();
            label1 = new Label();
            panelGen = new Panel();
            panelFrec = new Panel();
            panelPos = new Panel();
            pictureBox1 = new PictureBox();
            bxHorSentido = new ComboBox();
            bxVerSentido = new ComboBox();
            bxLinSentido = new ComboBox();
            btnConectarGpib = new Button();
            label2 = new Label();
            label3 = new Label();
            MonitorTimer = new System.Windows.Forms.Timer(components);
            btnConecatarPosicionador = new Button();
            btnDesconectarPosicionador = new Button();
            PicEngine = new PictureBox();
            labelSPAN = new Label();
            txtSPAN = new TextBox();
            label4 = new Label();
            btnCancelarBarrido = new Button();
            MovTiempo = new CheckBox();
            txtSeg = new TextBox();
            labelSeg = new Label();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)PicEngine).BeginInit();
            SuspendLayout();
            // 
            // txtMovHorInicio
            // 
            txtMovHorInicio.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovHorInicio.Location = new Point(173, 228);
            txtMovHorInicio.Name = "txtMovHorInicio";
            txtMovHorInicio.Size = new Size(99, 22);
            txtMovHorInicio.TabIndex = 3;
            txtMovHorInicio.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovVerInicio
            // 
            txtMovVerInicio.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovVerInicio.Location = new Point(173, 251);
            txtMovVerInicio.Name = "txtMovVerInicio";
            txtMovVerInicio.Size = new Size(99, 22);
            txtMovVerInicio.TabIndex = 4;
            txtMovVerInicio.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovLinInicio
            // 
            txtMovLinInicio.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovLinInicio.Location = new Point(173, 274);
            txtMovLinInicio.Name = "txtMovLinInicio";
            txtMovLinInicio.Size = new Size(99, 22);
            txtMovLinInicio.TabIndex = 5;
            txtMovLinInicio.TextAlign = HorizontalAlignment.Center;
            // 
            // labelFrecCent
            // 
            labelFrecCent.AutoSize = true;
            labelFrecCent.Font = new Font("Arial Narrow", 14.25F);
            labelFrecCent.ForeColor = SystemColors.ButtonHighlight;
            labelFrecCent.Location = new Point(22, 320);
            labelFrecCent.Name = "labelFrecCent";
            labelFrecCent.Size = new Size(142, 23);
            labelFrecCent.TabIndex = 6;
            labelFrecCent.Text = "Frecuencia Central";
            // 
            // txtFrecCent
            // 
            txtFrecCent.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtFrecCent.Location = new Point(173, 320);
            txtFrecCent.Name = "txtFrecCent";
            txtFrecCent.Size = new Size(99, 22);
            txtFrecCent.TabIndex = 7;
            txtFrecCent.TextAlign = HorizontalAlignment.Center;
            // 
            // labelAmplitud
            // 
            labelAmplitud.AutoSize = true;
            labelAmplitud.Font = new Font("Arial Narrow", 14.25F);
            labelAmplitud.ForeColor = SystemColors.ButtonHighlight;
            labelAmplitud.Location = new Point(22, 343);
            labelAmplitud.Name = "labelAmplitud";
            labelAmplitud.Size = new Size(139, 23);
            labelAmplitud.TabIndex = 8;
            labelAmplitud.Text = "Potencia de Salida";
            // 
            // txtAmp
            // 
            txtAmp.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtAmp.Location = new Point(173, 343);
            txtAmp.Name = "txtAmp";
            txtAmp.Size = new Size(99, 22);
            txtAmp.TabIndex = 9;
            txtAmp.TextAlign = HorizontalAlignment.Center;
            // 
            // labelInicio
            // 
            labelInicio.AutoSize = true;
            labelInicio.Font = new Font("Arial Narrow", 14.25F);
            labelInicio.ForeColor = SystemColors.ButtonHighlight;
            labelInicio.Location = new Point(173, 190);
            labelInicio.Name = "labelInicio";
            labelInicio.Size = new Size(45, 23);
            labelInicio.TabIndex = 10;
            labelInicio.Text = "Inicio";
            // 
            // txtMovLinPasos
            // 
            txtMovLinPasos.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovLinPasos.Location = new Point(278, 274);
            txtMovLinPasos.Name = "txtMovLinPasos";
            txtMovLinPasos.Size = new Size(99, 22);
            txtMovLinPasos.TabIndex = 13;
            txtMovLinPasos.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovVerPasos
            // 
            txtMovVerPasos.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovVerPasos.Location = new Point(278, 251);
            txtMovVerPasos.Name = "txtMovVerPasos";
            txtMovVerPasos.Size = new Size(99, 22);
            txtMovVerPasos.TabIndex = 12;
            txtMovVerPasos.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovHorPasos
            // 
            txtMovHorPasos.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovHorPasos.Location = new Point(278, 228);
            txtMovHorPasos.Name = "txtMovHorPasos";
            txtMovHorPasos.Size = new Size(99, 22);
            txtMovHorPasos.TabIndex = 11;
            txtMovHorPasos.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovLinFinal
            // 
            txtMovLinFinal.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovLinFinal.Location = new Point(383, 274);
            txtMovLinFinal.Name = "txtMovLinFinal";
            txtMovLinFinal.Size = new Size(99, 22);
            txtMovLinFinal.TabIndex = 16;
            txtMovLinFinal.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovVerFinal
            // 
            txtMovVerFinal.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovVerFinal.Location = new Point(383, 251);
            txtMovVerFinal.Name = "txtMovVerFinal";
            txtMovVerFinal.Size = new Size(99, 22);
            txtMovVerFinal.TabIndex = 15;
            txtMovVerFinal.TextAlign = HorizontalAlignment.Center;
            // 
            // txtMovHorFinal
            // 
            txtMovHorFinal.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovHorFinal.Location = new Point(383, 228);
            txtMovHorFinal.Name = "txtMovHorFinal";
            txtMovHorFinal.Size = new Size(99, 22);
            txtMovHorFinal.TabIndex = 14;
            txtMovHorFinal.TextAlign = HorizontalAlignment.Center;
            // 
            // labelPasos
            // 
            labelPasos.AutoSize = true;
            labelPasos.Font = new Font("Arial Narrow", 14.25F);
            labelPasos.ForeColor = SystemColors.ButtonHighlight;
            labelPasos.Location = new Point(278, 190);
            labelPasos.Name = "labelPasos";
            labelPasos.Size = new Size(54, 23);
            labelPasos.TabIndex = 17;
            labelPasos.Text = "Pasos";
            // 
            // labelFinal
            // 
            labelFinal.AutoSize = true;
            labelFinal.Font = new Font("Arial Narrow", 14.25F);
            labelFinal.ForeColor = SystemColors.ButtonHighlight;
            labelFinal.Location = new Point(383, 190);
            labelFinal.Name = "labelFinal";
            labelFinal.Size = new Size(44, 23);
            labelFinal.TabIndex = 18;
            labelFinal.Text = "Final";
            // 
            // labelMovIndividual
            // 
            labelMovIndividual.AutoSize = true;
            labelMovIndividual.Font = new Font("Arial Narrow", 14.25F);
            labelMovIndividual.ForeColor = SystemColors.ButtonHighlight;
            labelMovIndividual.Location = new Point(488, 179);
            labelMovIndividual.Name = "labelMovIndividual";
            labelMovIndividual.Size = new Size(88, 46);
            labelMovIndividual.TabIndex = 22;
            labelMovIndividual.Text = "Movimiento\r\nIndividual";
            // 
            // txtMovLinInd
            // 
            txtMovLinInd.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovLinInd.Location = new Point(488, 274);
            txtMovLinInd.Name = "txtMovLinInd";
            txtMovLinInd.Size = new Size(99, 22);
            txtMovLinInd.TabIndex = 21;
            txtMovLinInd.TextAlign = HorizontalAlignment.Center;
            txtMovLinInd.KeyDown += IndLinealEnter;
            // 
            // txtMovVerInd
            // 
            txtMovVerInd.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovVerInd.Location = new Point(488, 251);
            txtMovVerInd.Name = "txtMovVerInd";
            txtMovVerInd.Size = new Size(99, 22);
            txtMovVerInd.TabIndex = 20;
            txtMovVerInd.TextAlign = HorizontalAlignment.Center;
            txtMovVerInd.KeyDown += IndVerticalEnter;
            // 
            // txtMovHorInd
            // 
            txtMovHorInd.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtMovHorInd.Location = new Point(488, 228);
            txtMovHorInd.Name = "txtMovHorInd";
            txtMovHorInd.Size = new Size(99, 22);
            txtMovHorInd.TabIndex = 19;
            txtMovHorInd.TextAlign = HorizontalAlignment.Center;
            txtMovHorInd.KeyDown += IndHorizontalEnter;
            // 
            // checkedMovimiento
            // 
            checkedMovimiento.BackColor = Color.SlateBlue;
            checkedMovimiento.BorderStyle = BorderStyle.None;
            checkedMovimiento.CheckOnClick = true;
            checkedMovimiento.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            checkedMovimiento.ForeColor = SystemColors.ButtonHighlight;
            checkedMovimiento.FormattingEnabled = true;
            checkedMovimiento.Items.AddRange(new object[] { "Mov. Horizontal", "Mov. Vertical", "Mov. Lineal" });
            checkedMovimiento.Location = new Point(22, 228);
            checkedMovimiento.Name = "checkedMovimiento";
            checkedMovimiento.Size = new Size(139, 72);
            checkedMovimiento.TabIndex = 26;
            checkedMovimiento.ItemCheck += checkedMovimiento_ItemCheck;
            // 
            // labelGradosHor
            // 
            labelGradosHor.AutoSize = true;
            labelGradosHor.Font = new Font("Arial Narrow", 14.25F);
            labelGradosHor.ForeColor = SystemColors.ButtonHighlight;
            labelGradosHor.Location = new Point(593, 227);
            labelGradosHor.Name = "labelGradosHor";
            labelGradosHor.Size = new Size(63, 23);
            labelGradosHor.TabIndex = 27;
            labelGradosHor.Text = "grados.";
            // 
            // labelGradosVer
            // 
            labelGradosVer.AutoSize = true;
            labelGradosVer.Font = new Font("Arial Narrow", 14.25F);
            labelGradosVer.ForeColor = SystemColors.ButtonHighlight;
            labelGradosVer.Location = new Point(593, 251);
            labelGradosVer.Name = "labelGradosVer";
            labelGradosVer.Size = new Size(63, 23);
            labelGradosVer.TabIndex = 28;
            labelGradosVer.Text = "grados.";
            // 
            // labelCentimetrosLin
            // 
            labelCentimetrosLin.AutoSize = true;
            labelCentimetrosLin.Font = new Font("Arial Narrow", 14.25F);
            labelCentimetrosLin.ForeColor = SystemColors.ButtonHighlight;
            labelCentimetrosLin.Location = new Point(593, 277);
            labelCentimetrosLin.Name = "labelCentimetrosLin";
            labelCentimetrosLin.Size = new Size(35, 23);
            labelCentimetrosLin.TabIndex = 29;
            labelCentimetrosLin.Text = "cm.";
            // 
            // btnIniciarBarrido
            // 
            btnIniciarBarrido.BackColor = SystemColors.ButtonHighlight;
            btnIniciarBarrido.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnIniciarBarrido.Location = new Point(489, 318);
            btnIniciarBarrido.Name = "btnIniciarBarrido";
            btnIniciarBarrido.Size = new Size(133, 66);
            btnIniciarBarrido.TabIndex = 30;
            btnIniciarBarrido.Text = "Iniciar \r\nBarrido";
            btnIniciarBarrido.UseVisualStyleBackColor = false;
            btnIniciarBarrido.Click += btnIniciarBarrido_Click;
            // 
            // btnFijarReferencia
            // 
            btnFijarReferencia.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnFijarReferencia.Location = new Point(350, 318);
            btnFijarReferencia.Name = "btnFijarReferencia";
            btnFijarReferencia.Size = new Size(133, 66);
            btnFijarReferencia.TabIndex = 31;
            btnFijarReferencia.Text = "Fijar\r\nReferencia";
            btnFijarReferencia.UseVisualStyleBackColor = true;
            btnFijarReferencia.Click += btnFijarReferencia_Click;
            // 
            // labelEquiposConectados
            // 
            labelEquiposConectados.AutoSize = true;
            labelEquiposConectados.Font = new Font("Arial Narrow", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            labelEquiposConectados.ForeColor = SystemColors.ButtonHighlight;
            labelEquiposConectados.Location = new Point(527, 19);
            labelEquiposConectados.Name = "labelEquiposConectados";
            labelEquiposConectados.Size = new Size(68, 23);
            labelEquiposConectados.TabIndex = 32;
            labelEquiposConectados.Text = "Estado:";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Arial Narrow", 14.5F);
            label1.ForeColor = SystemColors.ButtonHighlight;
            label1.Location = new Point(524, 53);
            label1.Name = "label1";
            label1.Size = new Size(202, 72);
            label1.TabIndex = 33;
            label1.Text = "Analizador de Espectro\r\nGenerador de Frecuencias\r\nPosicionador de Antenas";
            // 
            // panelGen
            // 
            panelGen.BackColor = Color.DarkRed;
            panelGen.Location = new Point(732, 53);
            panelGen.Name = "panelGen";
            panelGen.Size = new Size(20, 20);
            panelGen.TabIndex = 34;
            // 
            // panelFrec
            // 
            panelFrec.BackColor = Color.DarkRed;
            panelFrec.Location = new Point(732, 79);
            panelFrec.Name = "panelFrec";
            panelFrec.Size = new Size(20, 20);
            panelFrec.TabIndex = 35;
            // 
            // panelPos
            // 
            panelPos.BackColor = Color.DarkRed;
            panelPos.Location = new Point(732, 105);
            panelPos.Name = "panelPos";
            panelPos.Size = new Size(20, 20);
            panelPos.TabIndex = 36;
            // 
            // pictureBox1
            // 
            pictureBox1.BackColor = Color.Transparent;
            pictureBox1.Image = (Image)resources.GetObject("pictureBox1.Image");
            pictureBox1.Location = new Point(22, 19);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(215, 134);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabIndex = 37;
            pictureBox1.TabStop = false;
            // 
            // bxHorSentido
            // 
            bxHorSentido.DropDownStyle = ComboBoxStyle.DropDownList;
            bxHorSentido.Font = new Font("Arial Narrow", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            bxHorSentido.FormattingEnabled = true;
            bxHorSentido.Items.AddRange(new object[] { "Antihorario.", "Horario." });
            bxHorSentido.Location = new Point(662, 227);
            bxHorSentido.Name = "bxHorSentido";
            bxHorSentido.Size = new Size(99, 23);
            bxHorSentido.TabIndex = 38;
            // 
            // bxVerSentido
            // 
            bxVerSentido.DropDownStyle = ComboBoxStyle.DropDownList;
            bxVerSentido.Font = new Font("Arial Narrow", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            bxVerSentido.FormattingEnabled = true;
            bxVerSentido.Items.AddRange(new object[] { "Antihorario.", "Horario." });
            bxVerSentido.Location = new Point(662, 252);
            bxVerSentido.Name = "bxVerSentido";
            bxVerSentido.Size = new Size(99, 23);
            bxVerSentido.TabIndex = 39;
            // 
            // bxLinSentido
            // 
            bxLinSentido.DropDownStyle = ComboBoxStyle.DropDownList;
            bxLinSentido.Font = new Font("Arial Narrow", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            bxLinSentido.FormattingEnabled = true;
            bxLinSentido.Items.AddRange(new object[] { "Izquierda.", "Derecha." });
            bxLinSentido.Location = new Point(662, 277);
            bxLinSentido.Name = "bxLinSentido";
            bxLinSentido.Size = new Size(99, 23);
            bxLinSentido.TabIndex = 40;
            // 
            // btnConectarGpib
            // 
            btnConectarGpib.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnConectarGpib.Location = new Point(210, 20);
            btnConectarGpib.Name = "btnConectarGpib";
            btnConectarGpib.Size = new Size(133, 66);
            btnConectarGpib.TabIndex = 41;
            btnConectarGpib.Text = "Conectar Equipos";
            btnConectarGpib.UseVisualStyleBackColor = true;
            btnConectarGpib.Click += BtnConectarGpib_Click;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Arial Narrow", 14.25F);
            label2.ForeColor = SystemColors.ButtonHighlight;
            label2.Location = new Point(278, 340);
            label2.Name = "label2";
            label2.Size = new Size(46, 23);
            label2.TabIndex = 42;
            label2.Text = "dBm.";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Font = new Font("Arial Narrow", 14.25F);
            label3.ForeColor = SystemColors.ButtonHighlight;
            label3.Location = new Point(278, 317);
            label3.Name = "label3";
            label3.Size = new Size(33, 23);
            label3.TabIndex = 43;
            label3.Text = "Hz.";
            // 
            // MonitorTimer
            // 
            MonitorTimer.Tick += MantenerConectado;
            // 
            // btnConecatarPosicionador
            // 
            btnConecatarPosicionador.Font = new Font("Arial Narrow", 14.25F);
            btnConecatarPosicionador.Location = new Point(349, 19);
            btnConecatarPosicionador.Name = "btnConecatarPosicionador";
            btnConecatarPosicionador.Size = new Size(133, 67);
            btnConecatarPosicionador.TabIndex = 44;
            btnConecatarPosicionador.Text = "Conectar\r\nPosicionador";
            btnConecatarPosicionador.UseVisualStyleBackColor = true;
            btnConecatarPosicionador.Click += btnConecatarPosicionador_Click;
            // 
            // btnDesconectarPosicionador
            // 
            btnDesconectarPosicionador.Font = new Font("Arial Narrow", 14.25F);
            btnDesconectarPosicionador.Location = new Point(349, 96);
            btnDesconectarPosicionador.Name = "btnDesconectarPosicionador";
            btnDesconectarPosicionador.Size = new Size(133, 67);
            btnDesconectarPosicionador.TabIndex = 45;
            btnDesconectarPosicionador.Text = "Desconectar\r\nPosicionador";
            btnDesconectarPosicionador.UseVisualStyleBackColor = true;
            btnDesconectarPosicionador.Click += btnDesconectarPosicionador_Click;
            // 
            // PicEngine
            // 
            PicEngine.BackgroundImage = Properties.Resources.Reloj_Blanco;
            PicEngine.BackgroundImageLayout = ImageLayout.Zoom;
            PicEngine.Location = new Point(610, 142);
            PicEngine.Name = "PicEngine";
            PicEngine.Size = new Size(62, 50);
            PicEngine.TabIndex = 46;
            PicEngine.TabStop = false;
            PicEngine.Visible = false;
            // 
            // labelSPAN
            // 
            labelSPAN.AutoSize = true;
            labelSPAN.Font = new Font("Arial Narrow", 14.25F);
            labelSPAN.ForeColor = SystemColors.ButtonHighlight;
            labelSPAN.Location = new Point(22, 366);
            labelSPAN.Name = "labelSPAN";
            labelSPAN.Size = new Size(127, 23);
            labelSPAN.TabIndex = 47;
            labelSPAN.Text = "SPAN (Opcional)";
            // 
            // txtSPAN
            // 
            txtSPAN.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtSPAN.Location = new Point(173, 366);
            txtSPAN.Name = "txtSPAN";
            txtSPAN.Size = new Size(99, 22);
            txtSPAN.TabIndex = 48;
            txtSPAN.TextAlign = HorizontalAlignment.Center;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Font = new Font("Arial Narrow", 14.25F);
            label4.ForeColor = SystemColors.ButtonHighlight;
            label4.Location = new Point(278, 365);
            label4.Name = "label4";
            label4.Size = new Size(33, 23);
            label4.TabIndex = 49;
            label4.Text = "Hz.";
            // 
            // btnCancelarBarrido
            // 
            btnCancelarBarrido.BackColor = SystemColors.ButtonHighlight;
            btnCancelarBarrido.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            btnCancelarBarrido.Location = new Point(628, 317);
            btnCancelarBarrido.Name = "btnCancelarBarrido";
            btnCancelarBarrido.Size = new Size(133, 66);
            btnCancelarBarrido.TabIndex = 50;
            btnCancelarBarrido.Text = "Cancelar \r\nBarrido";
            btnCancelarBarrido.UseVisualStyleBackColor = false;
            btnCancelarBarrido.Click += btnCancelarBarrido_Click;
            // 
            // MovTiempo
            // 
            MovTiempo.AutoSize = true;
            MovTiempo.Font = new Font("Arial Narrow", 14.25F, FontStyle.Regular, GraphicsUnit.Point, 0);
            MovTiempo.ForeColor = SystemColors.ButtonHighlight;
            MovTiempo.Location = new Point(22, 411);
            MovTiempo.Name = "MovTiempo";
            MovTiempo.Size = new Size(234, 27);
            MovTiempo.TabIndex = 51;
            MovTiempo.Text = "Barrido en función del tiempo.";
            MovTiempo.UseVisualStyleBackColor = true;
            MovTiempo.CheckStateChanged += MovTiempo_CheckStateChanged;
            // 
            // txtSeg
            // 
            txtSeg.Font = new Font("Arial", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            txtSeg.Location = new Point(262, 411);
            txtSeg.Name = "txtSeg";
            txtSeg.Size = new Size(99, 22);
            txtSeg.TabIndex = 52;
            txtSeg.TextAlign = HorizontalAlignment.Center;
            txtSeg.Visible = false;
            // 
            // labelSeg
            // 
            labelSeg.AutoSize = true;
            labelSeg.Font = new Font("Arial Narrow", 14.25F);
            labelSeg.ForeColor = SystemColors.ButtonHighlight;
            labelSeg.Location = new Point(367, 408);
            labelSeg.Name = "labelSeg";
            labelSeg.Size = new Size(84, 23);
            labelSeg.TabIndex = 53;
            labelSeg.Text = "segundos.";
            labelSeg.Visible = false;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.SlateBlue;
            ClientSize = new Size(800, 450);
            Controls.Add(labelSeg);
            Controls.Add(txtSeg);
            Controls.Add(MovTiempo);
            Controls.Add(btnCancelarBarrido);
            Controls.Add(label4);
            Controls.Add(txtSPAN);
            Controls.Add(labelSPAN);
            Controls.Add(PicEngine);
            Controls.Add(btnDesconectarPosicionador);
            Controls.Add(btnConecatarPosicionador);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(btnConectarGpib);
            Controls.Add(bxLinSentido);
            Controls.Add(bxVerSentido);
            Controls.Add(bxHorSentido);
            Controls.Add(pictureBox1);
            Controls.Add(panelPos);
            Controls.Add(panelFrec);
            Controls.Add(panelGen);
            Controls.Add(label1);
            Controls.Add(labelEquiposConectados);
            Controls.Add(btnFijarReferencia);
            Controls.Add(btnIniciarBarrido);
            Controls.Add(labelCentimetrosLin);
            Controls.Add(labelGradosVer);
            Controls.Add(labelGradosHor);
            Controls.Add(checkedMovimiento);
            Controls.Add(labelMovIndividual);
            Controls.Add(txtMovLinInd);
            Controls.Add(txtMovVerInd);
            Controls.Add(txtMovHorInd);
            Controls.Add(labelFinal);
            Controls.Add(labelPasos);
            Controls.Add(txtMovLinFinal);
            Controls.Add(txtMovVerFinal);
            Controls.Add(txtMovHorFinal);
            Controls.Add(txtMovLinPasos);
            Controls.Add(txtMovVerPasos);
            Controls.Add(txtMovHorPasos);
            Controls.Add(labelInicio);
            Controls.Add(txtAmp);
            Controls.Add(labelAmplitud);
            Controls.Add(txtFrecCent);
            Controls.Add(labelFrecCent);
            Controls.Add(txtMovLinInicio);
            Controls.Add(txtMovVerInicio);
            Controls.Add(txtMovHorInicio);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MdiChildrenMinimizedAnchorBottom = false;
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Controlador Azimut para Antenas Pequeñas";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            ((System.ComponentModel.ISupportInitialize)PicEngine).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private TextBox txtMovHorInicio;
        private TextBox txtMovVerInicio;
        private TextBox txtMovLinInicio;
        private Label labelFrecCent;
        private TextBox txtFrecCent;
        private Label labelAmplitud;
        private TextBox txtAmp;
        private Label labelInicio;
        private TextBox txtMovLinPasos;
        private TextBox txtMovVerPasos;
        private TextBox txtMovHorPasos;
        private TextBox txtMovLinFinal;
        private TextBox txtMovVerFinal;
        private TextBox txtMovHorFinal;
        private Label labelPasos;
        private Label labelFinal;
        private Label labelMovIndividual;
        private TextBox txtMovLinInd;
        private TextBox txtMovVerInd;
        private TextBox txtMovHorInd;
        private CheckedListBox checkedMovimiento;
        private Label labelGradosHor;
        private Label labelGradosVer;
        private Label labelCentimetrosLin;
        private Button btnIniciarBarrido;
        private Button btnFijarReferencia;
        private Label labelEquiposConectados;
        private Label label1;
        private Panel panelGen;
        private Panel panelFrec;
        private Panel panelPos;
        private PictureBox pictureBox1;
        private ComboBox bxHorSentido;
        private ComboBox bxVerSentido;
        private ComboBox bxLinSentido;
        private Button btnConectarGpib;
        private Label label2;
        private Label label3;
        private System.Windows.Forms.Timer MonitorTimer;
        private Button btnConecatarPosicionador;
        private Button btnDesconectarPosicionador;
        private PictureBox PicEngine;
        private Label labelSPAN;
        private TextBox txtSPAN;
        private Label label4;
        private Button btnCancelarBarrido;
        private CheckBox MovTiempo;
        private TextBox txtSeg;
        private Label labelSeg;
    }
}
