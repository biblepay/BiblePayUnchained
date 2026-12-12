namespace BBP.WIDGET.UI
{
    partial class UnivFinalExam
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

        #region Wisej.NET Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.txtAnswer = new Wisej.Web.TextBox();
            this.lblQuestion = new Wisej.Web.Label();
            this.lblTestingMode = new Wisej.Web.Label();
            this.lblYourAnswer = new Wisej.Web.Label();
            this.groupBox2 = new Wisej.Web.GroupBox();
            this.rbAnswerA = new Wisej.Web.RadioButton();
            this.rbAnswerB = new Wisej.Web.RadioButton();
            this.rbAnswerC = new Wisej.Web.RadioButton();
            this.rbAnswerD = new Wisej.Web.RadioButton();
            this.lblGrade = new Wisej.Web.Label();
            this.btnBack = new Wisej.Web.Button();
            this.btnNext = new Wisej.Web.Button();
            this.btnSwitch = new Wisej.Web.Button();
            this.btnGrade = new Wisej.Web.Button();
            this.lblElapsed = new Wisej.Web.Label();
            this.lblInfo = new Wisej.Web.Label();
            this.timer1 = new Wisej.Web.Timer(this.components);
            this.groupBox2.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtAnswer
            // 
            this.txtAnswer.Location = new System.Drawing.Point(127, 440);
            this.txtAnswer.Multiline = true;
            this.txtAnswer.Name = "txtAnswer";
            this.txtAnswer.Size = new System.Drawing.Size(840, 187);
            this.txtAnswer.TabIndex = 1;
            // 
            // lblQuestion
            // 
            this.lblQuestion.AutoSize = true;
            this.lblQuestion.Location = new System.Drawing.Point(127, 139);
            this.lblQuestion.Name = "lblQuestion";
            this.lblQuestion.Size = new System.Drawing.Size(86, 15);
            this.lblQuestion.TabIndex = 2;
            this.lblQuestion.Text = "lblQuestionNo";
            // 
            // lblTestingMode
            // 
            this.lblTestingMode.AutoSize = true;
            this.lblTestingMode.Location = new System.Drawing.Point(127, 104);
            this.lblTestingMode.Name = "lblTestingMode";
            this.lblTestingMode.Size = new System.Drawing.Size(50, 15);
            this.lblTestingMode.TabIndex = 3;
            this.lblTestingMode.Text = "lblMode";
            // 
            // lblYourAnswer
            // 
            this.lblYourAnswer.AutoSize = true;
            this.lblYourAnswer.Location = new System.Drawing.Point(127, 419);
            this.lblYourAnswer.Name = "lblYourAnswer";
            this.lblYourAnswer.Size = new System.Drawing.Size(114, 15);
            this.lblYourAnswer.TabIndex = 4;
            this.lblYourAnswer.Text = "Conments/Answer:";
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.rbAnswerD);
            this.groupBox2.Controls.Add(this.rbAnswerC);
            this.groupBox2.Controls.Add(this.rbAnswerB);
            this.groupBox2.Controls.Add(this.rbAnswerA);
            this.groupBox2.Location = new System.Drawing.Point(127, 198);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(840, 183);
            this.groupBox2.TabIndex = 5;
            this.groupBox2.Text = "Your Answer";
            // 
            // rbAnswerA
            // 
            this.rbAnswerA.Location = new System.Drawing.Point(36, 36);
            this.rbAnswerA.Name = "rbAnswerA";
            this.rbAnswerA.Size = new System.Drawing.Size(94, 20);
            this.rbAnswerA.TabIndex = 0;
            this.rbAnswerA.TabStop = true;
            this.rbAnswerA.Text = "rbAnswerA";
            // 
            // rbAnswerB
            // 
            this.rbAnswerB.Location = new System.Drawing.Point(36, 74);
            this.rbAnswerB.Name = "rbAnswerB";
            this.rbAnswerB.Size = new System.Drawing.Size(94, 20);
            this.rbAnswerB.TabIndex = 1;
            this.rbAnswerB.TabStop = true;
            this.rbAnswerB.Text = "rbAnswerA";
            // 
            // rbAnswerC
            // 
            this.rbAnswerC.Location = new System.Drawing.Point(36, 109);
            this.rbAnswerC.Name = "rbAnswerC";
            this.rbAnswerC.Size = new System.Drawing.Size(94, 20);
            this.rbAnswerC.TabIndex = 2;
            this.rbAnswerC.TabStop = true;
            this.rbAnswerC.Text = "rbAnswerA";
            // 
            // rbAnswerD
            // 
            this.rbAnswerD.Location = new System.Drawing.Point(36, 145);
            this.rbAnswerD.Name = "rbAnswerD";
            this.rbAnswerD.Size = new System.Drawing.Size(94, 20);
            this.rbAnswerD.TabIndex = 3;
            this.rbAnswerD.TabStop = true;
            this.rbAnswerD.Text = "rbAnswerA";
            // 
            // lblGrade
            // 
            this.lblGrade.AutoSize = true;
            this.lblGrade.Location = new System.Drawing.Point(127, 387);
            this.lblGrade.Name = "lblGrade";
            this.lblGrade.Size = new System.Drawing.Size(54, 15);
            this.lblGrade.TabIndex = 4;
            this.lblGrade.Text = "lblGrade";
            // 
            // btnBack
            // 
            this.btnBack.Location = new System.Drawing.Point(127, 648);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(133, 46);
            this.btnBack.TabIndex = 6;
            this.btnBack.Text = "Back";
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // btnNext
            // 
            this.btnNext.Location = new System.Drawing.Point(281, 648);
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(133, 46);
            this.btnNext.TabIndex = 7;
            this.btnNext.Text = "Next";
            this.btnNext.Click += new System.EventHandler(this.btnNext_Click);
            // 
            // btnSwitch
            // 
            this.btnSwitch.Location = new System.Drawing.Point(437, 648);
            this.btnSwitch.Name = "btnSwitch";
            this.btnSwitch.Size = new System.Drawing.Size(133, 46);
            this.btnSwitch.TabIndex = 8;
            this.btnSwitch.Text = "Switch";
            this.btnSwitch.Click += new System.EventHandler(this.btnSwitch_Click);
            // 
            // btnGrade
            // 
            this.btnGrade.Location = new System.Drawing.Point(598, 648);
            this.btnGrade.Name = "btnGrade";
            this.btnGrade.Size = new System.Drawing.Size(133, 46);
            this.btnGrade.TabIndex = 9;
            this.btnGrade.Text = "Grade";
            this.btnGrade.Click += new System.EventHandler(this.btnGrade_Click);
            // 
            // lblElapsed
            // 
            this.lblElapsed.AutoSize = true;
            this.lblElapsed.Location = new System.Drawing.Point(920, 648);
            this.lblElapsed.Name = "lblElapsed";
            this.lblElapsed.Size = new System.Drawing.Size(51, 15);
            this.lblElapsed.TabIndex = 10;
            this.lblElapsed.Text = "Elapsed";
            // 
            // lblInfo
            // 
            this.lblInfo.AutoSize = true;
            this.lblInfo.Font = new System.Drawing.Font("@defaultBold", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblInfo.Location = new System.Drawing.Point(127, 47);
            this.lblInfo.Name = "lblInfo";
            this.lblInfo.Size = new System.Drawing.Size(43, 15);
            this.lblInfo.TabIndex = 11;
            this.lblInfo.Text = "lblInfo";
            // 
            // timer1
            // 
            this.timer1.Enabled = true;
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // UnivFinalExam
            // 
            this.ClientSize = new System.Drawing.Size(1210, 733);
            this.Controls.Add(this.lblInfo);
            this.Controls.Add(this.lblElapsed);
            this.Controls.Add(this.btnGrade);
            this.Controls.Add(this.btnSwitch);
            this.Controls.Add(this.btnNext);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.lblGrade);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.lblYourAnswer);
            this.Controls.Add(this.lblTestingMode);
            this.Controls.Add(this.lblQuestion);
            this.Controls.Add(this.txtAnswer);
            this.Name = "UnivFinalExam";
            this.Text = "Univ Final Exam";
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Wisej.Web.Button btnBEP20Wallet;
        private Wisej.Web.Button btnExchange;
        private Wisej.Web.Button btnBBPWallet;
        private Wisej.Web.Button btnMintCoins;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Label label2;
        private Wisej.Web.Label label1;
        private Wisej.Web.Button button1;
        private Wisej.Web.TaskBar taskBar1;
        private Wisej.Web.Button btnPortfolioBuilder;
        private Wisej.Web.Button btnOptionTools;
        private UserControlConnectToMetaMask userControlConnectToMetaMask1;
        private Wisej.Web.TextBox txtAnswer;
        private Wisej.Web.Label lblQuestion;
        private Wisej.Web.Label lblTestingMode;
        private Wisej.Web.Label lblYourAnswer;
        private Wisej.Web.GroupBox groupBox2;
        private Wisej.Web.RadioButton rbAnswerD;
        private Wisej.Web.RadioButton rbAnswerC;
        private Wisej.Web.RadioButton rbAnswerB;
        private Wisej.Web.RadioButton rbAnswerA;
        private Wisej.Web.Label lblGrade;
        private Wisej.Web.Button btnBack;
        private Wisej.Web.Button btnNext;
        private Wisej.Web.Button btnSwitch;
        private Wisej.Web.Button btnGrade;
        private Wisej.Web.Label lblElapsed;
        private Wisej.Web.Label lblInfo;
        private Wisej.Web.Timer timer1;
    }

}
