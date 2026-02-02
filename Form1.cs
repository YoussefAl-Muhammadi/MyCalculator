using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MyCalculator
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private string SolveParentheses(string expression)
        {
            int openIndex = expression.LastIndexOf('(');

            if (openIndex == -1)
            {
                if (expression.Contains(')'))
                    throw new FormatException("Invalid Expression: Found ')' without matching '('");
                else
                    return expression;
            }

            int closeIndex = expression.IndexOf(")");

            if (closeIndex == -1)
            {
                throw new FormatException("Invalid Expression: Found '(' without matching ')'");
            }

            string innerMath = expression.Substring(openIndex + 1, closeIndex - openIndex - 1);

            string innerResult = CalculateOperation(innerMath);

            /* * تنبيه هام: لماذا لا نستخدم string.Replace؟
             * دالة Replace تقوم باستبدال "جميع" النصوص المتشابهة في السطر (Matching by Value).
             * هذا قد يسبب كوارث حسابية، مثل استبدال رقم '5' الموجود داخل الرقم '105'،
             * أو استبدال قوس مكرر في مكان آخر من المعادلة.
             * * الحل: نستخدم الاستبدال "المعتمد على المكان" (Index-Based)
             * عن طريق دمج Remove و Insert لضمان استبدال هذا الجزء المحدد فقط بدقة.
             */

            string newExp = expression.Remove(openIndex, closeIndex - openIndex + 1).Insert(openIndex, innerResult);

            /*
            // 6. التكرار (Recursion Call) - "تسليم الراية"
            // نرسل التعبير الجديد (بعد القص والتبسيط) لنفس الدالة مرة أخرى لتبدأ دورة جديدة.
            // لماذا نستخدم return هنا؟
            // لأننا نحتاج لربط النتائج ببعضها (Chaining). عندما تصل الدالة لآخر لفة (Base Case) وتعطي النتيجة النهائية،
            // ستقوم كلمة return بتمرير هذه النتيجة "إلى الخلف" عبر كل اللفات السابقة حتى تصل للمستخدم في النهاية.
            */

            return CalculateOperation(newExp);
            // تذكر شرط التوقف من البداية فوق
        }

        private double Calculate(double n1, double n2, char op)
        {
            switch (op)
            {
                case '*':
                    return n1 * n2;

                case '/':
                    // التحقق من القسمة على صفر
                    // وهنا يوضح اكثر فائدة التقسيم في معالجة الاخطاء بسهولة وبطريقة منظم ونظيف
                    if (n2 == 0)
                    {
                        throw new DivideByZeroException("Cannot divide by zero.");

                    }
                    return n1 / n2;

                case '+':
                    return n1 + n2;

                case '-':
                    return n1 - n2;

                default:
                    // الإبلاغ عن أن "المعامل" (Argument) الممرر للدالة غير صالح
                    throw new ArgumentException("Invalid operator: " + op);
            }
        }

        private int GetPriorityIndex(string expression)
        {
            int multiplyIndex = expression.IndexOf('*');
            int divideIndex = expression.IndexOf('/');
            int priorityOperatorIndex = -1;


            /*
            * استراتيجية تحديد الأولويات (Design Decision):
            * -------------------------------------------------
            * لماذا نفحص الضرب والقسمة معاً (Group Check) بدلاً من الفحص المتسلسل؟
            * * 1. المنطق الرياضي (Equal Rank): الضرب والقسمة من نفس "الطبقة". لا يوجد أسبقية لأحدهما على الآخر،
            * لذا نحددهم جميعاً ونختار الأقرب لليسار (Left-to-Right Associativity).
            * * 2. قابلية التوسع (Scalability): هذا التصميم يسهل إضافة عمليات أخرى من نفس الرتبة مستقبلاً 
            * (مثل باقي القسمة %) بمجرد إضافتها للمجموعة، دون الحاجة لإعادة هيكلة شروط الـ if المتداخلة.
            * * 3. سهولة القراءة (Readability): تجنبنا تعقيد الـ Nested Ifs وجعلنا الكود يعكس القواعد الرياضية بوضوح.
            */

            if (multiplyIndex != -1 || divideIndex != -1)
            {
                if (multiplyIndex != -1 && divideIndex != -1)
                    priorityOperatorIndex = multiplyIndex < divideIndex ? multiplyIndex : divideIndex;
                else
                    priorityOperatorIndex = multiplyIndex != -1 ? multiplyIndex : divideIndex;
            }

            if (priorityOperatorIndex == -1)
            {
                int addIndex = expression.IndexOf('+');
                // ابدأ البحث عن السالب من الخانة رقم 1 (تجاهل الخانة 0)
                // ده هيحميلك الإشارة السالبة اللي في بداية الرقم الأول
                int subtractIndex = expression.IndexOf('-', 1);

                if (addIndex != -1 || subtractIndex != -1)
                {
                    if (addIndex != -1 && subtractIndex != -1)
                        priorityOperatorIndex = addIndex < subtractIndex ? addIndex : subtractIndex;
                    else
                        priorityOperatorIndex = addIndex != -1 ? addIndex : subtractIndex;
                }

            }

            return priorityOperatorIndex;
        }

        private double GetRightNumber(string expression, int operatorIndex, out int endIndex)
        {

            /*
             * ملاحظة معمارية (Architecture Note): حدود الثقة (Trust Boundaries)
             * ---------------------------------------------------------------
             * لماذا لا يوجد كود تحقق (Validation) مكثف في هذه الدالة؟
             * 1. السياق: هذه دالة مساعدة خاصة (Private Helper)، لا يتم استدعاؤها إلا من قبل دوال موثوقة.
             * 2. عدم التكرار: الدالة المستدعية (Caller) قامت بالفعل بالتحقق من صحة البيانات (Sanitization).
             * 3. الأداء والنظافة: تكرار الشروط هنا يعتبر (Redundant Code)، يستهلك المعالج ويشوش على المنطق الأساسي.
             * المبدأ: "الحارس يفحص عند البوابة، والعامل ينفذ في الداخل بثقة".
             */

            int startIndex = operatorIndex + 1;

            // 1. حماية أولى: التأكد إننا لم نصل لنهاية السطر (مثال: "5+")
            // ولتاكد ان العلامه ليست في الاخر 
            if (startIndex >= expression.Length)
            {
                throw new FormatException("Syntax Error: Expression ends incompletely after operator.");
            }


            char firstChar = expression[startIndex];
            // لتاكد ان ليس هناك ادخالات غريب
            if ("+)*/".Contains(firstChar))
            {
                throw new FormatException($"Syntax Error: Unexpected token '{firstChar}' found after operator.");
            }

            /*
             * تحسين الأداء وإدارة الذاكرة (Performance Optimization):
             * -------------------------------------------------------
             * لماذا نستخدم الاندكس والقص (Substring) بدلاً من تجميع النص (Concatenation) داخل اللوب؟
             * 1. طبيعة النصوص (String Immutability): في C#، النصوص لا تتعدل. أي عملية جمع (+=)
             * تؤدي لحجز مكان جديد في الذاكرة ونسخ النص القديم + الجديد، مما يهلك الرام (High GC Pressure).
             * 2. الحل الهندسي: بدلاً من إنشاء عشرات النصوص المؤقتة داخل اللوب،
             * نستخدم اللوب فقط لتحديد "بداية ونهاية" الرقم، ثم نقص النص مرة واحدة في النهاية باستخدام Substring.
             * -> النتيجة: كائن واحد فقط في الذاكرة = أداء أسرع واستهلاك أقل للموارد.
             */

            endIndex = startIndex;

            while (true)
            {
                if (endIndex >= (expression.Length - 1))
                    break;
                // هنا افضل استخدام فكرة الصندوق الاسود بدل فانكشن التحقق اذا كان رقم ام لا لانه سيجعلني افضل اضيف تحققات لو وددت ان اضيف شيء ليس حرف ك النقطه
                if ("+)*/-".Contains(expression[endIndex + 1]))
                {
                    break;
                }
                endIndex++;
            }
            // لو باخد السالب وطلع لوحده
            if (endIndex - startIndex + 1 == 1 && expression[endIndex] == '-')
                throw new FormatException("Invalid number format: Isolated negative sign.");

            /*
             * استراتيجية التحقق (Validation Strategy): التحقق المفوض (Delegated Validation)
             * -------------------------------------------------------------------------
             * بدلاً من تعقيد اللوب بشروط فحص تنسيق الأرقام (مثل تعدد النقاط العشرية 5.5.5)،
             * قمنا بتبسيط اللوب لتركز فقط على "حدود" الرقم (أين يبدأ وأين ينتهي).
             * نترك مهمة التحقق من صحة "شكل" الرقم للدالة المتخصصة (double.Parse).
             * الفائدة: كود أنظف، أسرع، وعدم إعادة اختراع العجلة.
             */

            return double.Parse(expression.Substring(startIndex, endIndex - startIndex + 1));

        }

        private double GetLeftNumber(string expression, int operatorIndex, out int startIndex)
        {
            int endIndex = operatorIndex - 1;

            // من البداية علجنا امر عدم اخذ سالب في الاول
            if (endIndex < 0)
                throw new FormatException("Syntax Error: Operator found at start without left number.");


            char prevChar = expression[endIndex];
            if ("+-*/(".Contains(prevChar))
                throw new FormatException($"Syntax Error: Unexpected token '{prevChar}' found BEFORE operator.");

            startIndex = endIndex;
            while (true)
            {
                if (startIndex - 1 < 0)
                    break;

                if ("+-(*/".Contains(expression[startIndex - 1]))
                    break;

                startIndex--;
            }

            // لمعالجة الارقام السالب
            if (startIndex == 1 && expression[startIndex - 1] == '-')
                startIndex--;

            return double.Parse(expression.Substring(startIndex, endIndex - startIndex + 1));
        }

        private string ApplyOperation(string expression, int operatorIndex)
        {

            if (operatorIndex < 0 || operatorIndex >= expression.Length)
            {
                // هذا خطأ برمجي منك أنت (Bug) ولا علاقة له بالمستخدم
                throw new ArgumentOutOfRangeException("operatorIndex", "Critical Error: Index cannot be negative!");
            }

            char op = expression[operatorIndex];

            // or هذا الشرط سريع بدل اظل اعمل شروط 
            if (!"+-*/".Contains(op))
            {
                throw new InvalidOperationException($"Target character '{op}' is not an operator.");
            }

            double num1 = GetLeftNumber(expression, operatorIndex, out int startIndex);
            double num2 = GetRightNumber(expression, operatorIndex, out int endIndex);

            double result = Calculate(num1, num2, op);

            return expression.Remove(startIndex, endIndex - startIndex + 1).Insert(startIndex, result.ToString());
        }

        private string CalculateOperation(string expression)
        {
            expression = SolveParentheses(expression);
            int operatorIndex = GetPriorityIndex(expression);
            if (operatorIndex != -1)
            {
                expression = ApplyOperation(expression, operatorIndex);
                return CalculateOperation(expression);
            }
            return expression;
        }

        private void Input_Click(object sender, EventArgs e)
        {
            Button btn = (Button)sender;

            txtDisplay.Text += btn.Tag.ToString();
        }

        // فصل ازرار الادخال وزر عملية الناتج النهائي
        private void Equals_Click(object sender, EventArgs e)
        {
            try
            {
                txtDisplay.Text = CalculateOperation(txtDisplay.Text);
            }
            catch (DivideByZeroException)
            {
                MessageBox.Show("لا يمكن القسمة على صفر!", "Math Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtDisplay.Text = "Error";
            }
            catch (FormatException ex)
            {
                MessageBox.Show(ex.Message, "Syntax Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ غير متوقع: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (txtDisplay.Text.Length > 0)
                txtDisplay.Text = txtDisplay.Text.Remove(txtDisplay.Text.Length - 1, 1);
        }

        private void button10_Click(object sender, EventArgs e)
        {
            txtDisplay.Text = "";
        }
    }
}