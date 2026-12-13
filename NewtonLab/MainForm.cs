using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace NewtonLab {
  public class MainForm : Form {
    private TextBox formulaBox;
    private TextBox leftBox;
    private TextBox rightBox;
    private TextBox accuracyBox;
    private Label resultLabel;
    private Label stepLabel;
    private Chart functionChart;
    private ListBox stepsList;
    private ToolStripMenuItem firstItem;
    private ToolStripMenuItem previousItem;
    private ToolStripMenuItem nextItem;
    private ToolStripMenuItem lastItem;
    private ToolStripMenuItem zoomItem;
    private double domainLeft, domainRight, visibleRight;
    private Formula formula;
    private NewtonMethod method;
    private int currentStep;
    private int graphPointCount;
    private bool updatingSteps;
    private double offsetX;
    private double scaleX;
    private double offsetY;
    private double scaleY;

    public MainForm() {
      graphPointCount = 800;
      Text = "Лабораторная работа №2 — Метод Ньютона";
      Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
      ClientSize = new Size(1080, 720);
      MinimumSize = new Size(920, 650);
      StartPosition = FormStartPosition.CenterScreen;
      Font = new Font("Segoe UI", 10.0f);
      AutoScaleMode = AutoScaleMode.Dpi;
      BackColor = Color.White;
      buildInterface();
      clearResult();
    }

    private void buildInterface() {
      MenuStrip menu;
      ToolStripMenuItem calculateItem;
      ToolStripMenuItem clearItem;
      ToolStripMenuItem helpItem;
      TableLayoutPanel layout;
      TableLayoutPanel inputLayout;
      TableLayoutPanel chartLayout;
      Label hintLabel;
      ChartArea chartArea;
      Series functionSeries;
      Series pathSeries;
      Series pointSeries;
      Series minimumSeries;

      menu = new MenuStrip();
      calculateItem = new ToolStripMenuItem("Рассчитать");
      clearItem = new ToolStripMenuItem("Очистить");
      firstItem = new ToolStripMenuItem("К началу");
      previousItem = new ToolStripMenuItem("Предыдущий шаг");
      nextItem = new ToolStripMenuItem("Следующий шаг");
      lastItem = new ToolStripMenuItem("К результату");
      zoomItem = new ToolStripMenuItem("Приблизить шаг");
      zoomItem.CheckOnClick = true;
      zoomItem.Click += delegate { refreshGraph(); };
      helpItem = new ToolStripMenuItem("Справка");
      calculateItem.ShortcutKeys = Keys.F5;
      previousItem.ShortcutKeys = Keys.Control | Keys.Left;
      nextItem.ShortcutKeys = Keys.Control | Keys.Right;
      calculateItem.Click += calculateClick;
      clearItem.Click += clearClick;
      firstItem.Click += firstClick;
      previousItem.Click += previousClick;
      nextItem.Click += nextClick;
      lastItem.Click += lastClick;
      helpItem.Click += helpClick;
      menu.Items.AddRange(new ToolStripItem[] {
        calculateItem, clearItem, firstItem, previousItem, nextItem, lastItem, zoomItem, helpItem
      });
      MainMenuStrip = menu;

      layout = new TableLayoutPanel();
      layout.Dock = DockStyle.Fill;
      layout.Padding = new Padding(16, 8, 16, 12);
      layout.ColumnCount = 1;
      layout.RowCount = 5;
      layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104.0f));
      layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
      layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f));
      layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
      layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

      inputLayout = new TableLayoutPanel();
      inputLayout.Dock = DockStyle.Fill;
      inputLayout.ColumnCount = 6;
      inputLayout.RowCount = 2;
      inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58.0f));
      inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34.0f));
      inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44.0f));
      inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.0f));
      inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110.0f));
      inputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.0f));
      inputLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50.0f));
      inputLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50.0f));
      formulaBox = makeTextBox("(x - 2)^2 + 1", "Формула функции");
      leftBox = makeTextBox("-5", "Левая граница a");
      rightBox = makeTextBox("5", "Правая граница b");
      accuracyBox = makeTextBox("0,0001", "Точность e");
      inputLayout.Controls.Add(makeLabel("f(x) ="), 0, 0);
      inputLayout.Controls.Add(formulaBox, 1, 0);
      inputLayout.SetColumnSpan(formulaBox, 5);
      inputLayout.Controls.Add(makeLabel("a ="), 0, 1);
      inputLayout.Controls.Add(leftBox, 1, 1);
      inputLayout.Controls.Add(makeLabel("b ="), 2, 1);
      inputLayout.Controls.Add(rightBox, 3, 1);
      inputLayout.Controls.Add(makeLabel("Точность e ="), 4, 1);
      inputLayout.Controls.Add(accuracyBox, 5, 1);

      resultLabel = makeLabel("");
      resultLabel.MinimumSize = new Size(0, Font.Height * 2);
      resultLabel.Font = new Font(Font, FontStyle.Bold);
      resultLabel.ForeColor = Color.FromArgb(25, 80, 135);
      chartLayout = new TableLayoutPanel();
      chartLayout.Dock = DockStyle.Fill;
      chartLayout.ColumnCount = 2;
      chartLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 74.0f));
      chartLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26.0f));
      chartLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f));

      functionChart = new Chart();
      functionChart.Dock = DockStyle.Fill;
      functionChart.AccessibleName = "График функции и приближения к минимуму";
      chartArea = new ChartArea("functionArea");
      chartArea.AxisX.Title = "x";
      chartArea.AxisY.Title = "f(x)";
      chartArea.AxisX.LabelStyle.Format = "G5";
      chartArea.AxisY.LabelStyle.Format = "G5";
      chartArea.AxisX.MajorGrid.LineColor = Color.Gainsboro;
      chartArea.AxisY.MajorGrid.LineColor = Color.Gainsboro;
      chartArea.AxisX.IsStartedFromZero = false;
      chartArea.AxisY.IsStartedFromZero = false;
      functionChart.ChartAreas.Add(chartArea);
      functionChart.Legends.Add(new Legend("legend"));
      functionChart.Legends[0].Docking = Docking.Bottom;

      functionSeries = new Series("f(x)");
      functionSeries.ChartType = SeriesChartType.Line;
      functionSeries.Color = Color.RoyalBlue;
      functionSeries.BorderWidth = 2;
      pathSeries = new Series("Приближения");
      pathSeries.ChartType = SeriesChartType.Point;
      pathSeries.Color = Color.Gray;
      pathSeries.MarkerSize = 6;
      pointSeries = new Series("Текущий шаг");
      pointSeries.ChartType = SeriesChartType.Point;
      pointSeries.Color = Color.DarkOrange;
      pointSeries.MarkerSize = 11;
      minimumSeries = new Series("Минимум");
      minimumSeries.ChartType = SeriesChartType.Point;
      minimumSeries.Color = Color.Crimson;
      minimumSeries.MarkerStyle = MarkerStyle.Diamond;
      minimumSeries.MarkerSize = 18;
      minimumSeries.MarkerColor = Color.Transparent;
      minimumSeries.MarkerBorderColor = Color.Crimson;
      minimumSeries.MarkerBorderWidth = 2;
      functionChart.Series.Add(functionSeries);
      functionChart.Series.Add(pathSeries);
      functionChart.Series.Add(pointSeries);
      functionChart.Series.Add(minimumSeries);

      stepsList = new ListBox();
      stepsList.Dock = DockStyle.Fill;
      stepsList.IntegralHeight = false;
      stepsList.HorizontalScrollbar = true;

      stepsList.AccessibleName = "История приближений";
      stepsList.SelectedIndexChanged += stepSelected;
      chartLayout.Controls.Add(functionChart, 0, 0);
      chartLayout.Controls.Add(stepsList, 1, 0);
      stepLabel = makeLabel("");
      stepLabel.MinimumSize = new Size(0, Font.Height * 2);
      hintLabel = makeLabel("Формула: +  -  *  /  ^  ( )  sin  cos  tan  exp  ln  log  sqrt  abs  pi  e. Углы в радианах.\nВведите данные и выберите «Рассчитать» (F5). Действия находятся в верхнем меню.");
      hintLabel.Font = new Font("Segoe UI", 9.0f);
      hintLabel.ForeColor = Color.DimGray;
      layout.Controls.Add(inputLayout, 0, 0);
      layout.Controls.Add(resultLabel, 0, 1);
      layout.Controls.Add(chartLayout, 0, 2);
      layout.Controls.Add(stepLabel, 0, 3);
      layout.Controls.Add(hintLabel, 0, 4);
      Controls.Add(layout);
      Controls.Add(menu);

      formulaBox.TextChanged += inputChanged;
      leftBox.TextChanged += inputChanged;
      rightBox.TextChanged += inputChanged;
      accuracyBox.TextChanged += inputChanged;
    }

    private Label makeLabel(string text) {
      Label label;

      label = new Label();
      label.Text = text;
      label.AutoSize = true;
      label.Margin = new Padding(3, 5, 3, 5);
      label.Dock = DockStyle.Fill;
      label.TextAlign = ContentAlignment.MiddleLeft;
      return label;
    }

    private TextBox makeTextBox(string text, string accessibleName) {
      TextBox textBox;

      textBox = new TextBox();
      textBox.Text = text;
      textBox.AccessibleName = accessibleName;
      textBox.Dock = DockStyle.Fill;
      textBox.Margin = new Padding(3, 10, 12, 3);
      return textBox;
    }

    private double readNumber(TextBox textBox, string name) {
      string text;
      double number;

      text = textBox.Text.Trim().Replace(',', '.');
      if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
          || double.IsNaN(number) || double.IsInfinity(number)) {
        textBox.Focus();
        throw new ArgumentException("Поле «" + name + "» должно содержать конечное вещественное число.");
      }
      return number;
    }

    private void calculateClick(object sender, EventArgs eventArgs) {
      double left;
      double right;
      double accuracy;
      int pointIndex;

      clearResult();
      try {
        left = readNumber(leftBox, "a");
        right = readNumber(rightBox, "b");
        accuracy = readNumber(accuracyBox, "e");
        formula = new Formula(formulaBox.Text);
        method = new NewtonMethod(formula);
        method.calculate(left, right, accuracy);

        domainLeft = left;
        domainRight = right;
        drawGraph(left, right);
        zoomItem.Enabled = true;
        for (pointIndex = 0; pointIndex < method.points.Count; pointIndex++) {
          stepsList.Items.Add(pointIndex + ": x = " + method.points[pointIndex].ToString("R"));
        }
        resultLabel.Text = "Локальный минимум: x = " + method.minimumX.ToString("R")
          + ";  f(x) = " + method.minimumY.ToString("R")
          + ";  итераций: " + (method.points.Count - 1) + ".\n"
          + "Точность по отрезку: R = " + method.errorBound.ToString("G6") + " ≤ e = " + method.accuracy.ToString("G6") + ".";
        if (method.isBoundary) {
          resultLabel.Text = "Минимум на границе: x = " + method.minimumX.ToString("R")
            + ";  f(x) = " + method.minimumY.ToString("R") + ".\n"
            + "Проверено одностороннее условие минимума на [a, b].";
        }
        currentStep = method.points.Count - 1;
        showStep();
      } catch (ArgumentException error) {
        clearResult();
        MessageBox.Show(this, error.Message, "Проверьте входные данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
      } catch (ArithmeticException error) {
        clearResult();
        MessageBox.Show(this, error.Message, "Ошибка вычислений", MessageBoxButtons.OK, MessageBoxIcon.Warning);
      } catch (InvalidOperationException) {
        clearResult();
        MessageBox.Show(this, "Не удалось построить график. Выберите меньший интервал или другие значения функции.",
          "Ошибка построения графика", MessageBoxButtons.OK, MessageBoxIcon.Warning);
      }
    }

    // Keep chart coordinates small even when the interval is tiny or far from zero.
    private void configureAxis(Axis axis, string name, double origin, double span) {
      axis.CustomLabels.Clear();
      // WinForms treats an all-zero X series as indexed. Keep X in [1, 2].
      double start = name == "x" ? 1.0 : 0.0;
      axis.Minimum = start - 0.125;
      axis.Maximum = start + 1.125;
      axis.Interval = 0.25;
      axis.IntervalOffset = 0.125;
      axis.IsLabelAutoFit = false;
      axis.LabelStyle.Font = functionChart.Font;
      bool relative = Math.Abs(origin) > span * 100;
      axis.Title = relative ? name + " − (" + origin.ToString("R") + ")" : name;
      for (int i = 0; i <= 4; i++) {
        double t = i / 4.0;
        double number = relative ? span * t : origin + span * t;
        if (Math.Abs(number) < span * 1e-14) number = 0;
        axis.CustomLabels.Add(start + t - 0.125, start + t + 0.125, number.ToString("G5"));
      }
    }

    private void refreshGraph() {
      if (method == null) return;
      double left = domainLeft, right = domainRight;
      if (zoomItem.Checked) {
        double center = method.steps[currentStep].x;
        double radius = Math.Max((right - left) / 200, Math.Abs(center) * 1e-13);
        left = Math.Max(domainLeft, center - radius);
        right = Math.Min(domainRight, center + radius);
        if (left >= right) {
          zoomItem.Checked = false;
          left = domainLeft;
          right = domainRight;
        }
      }
      try {
        drawGraph(left, right);
        showStep();
      } catch (ArgumentException error) {
        clearResult();
        MessageBox.Show(this, error.Message, "Проверьте интервал", MessageBoxButtons.OK, MessageBoxIcon.Warning);
      }
    }

    private void drawGraph(double left, double right) {
      functionChart.Series[0].Points.Clear();
      visibleRight = right;
      var samples = new System.Collections.Generic.SortedDictionary<double, double>();
      offsetX = left;
      scaleX = right - left;
      for (int i = 0; i <= graphPointCount; i++) {
        double x = i == graphPointCount ? right : left + scaleX * ((double)i / graphPointCount);
        samples[x] = formula.calculate(x);
      }
      // Include extrema between sample nodes so the marker lies on the curve.
      foreach (Iteration step in method.steps)
        if (step.x >= left && step.x <= right) samples[step.x] = step.value;
      offsetY = double.PositiveInfinity;
      double top = double.NegativeInfinity;
      foreach (double y in samples.Values) {
        offsetY = Math.Min(offsetY, y);
        top = Math.Max(top, y);
      }
      scaleY = top - offsetY;
      if (double.IsInfinity(scaleY))
        throw new ArgumentException("Слишком большой диапазон значений. Сузьте интервал.");
      if (scaleY == 0) {
        scaleY = Math.Max(1, Math.Abs(top)) * 0.01;
        offsetY -= scaleY / 2;
      }
      ChartArea area = functionChart.ChartAreas[0];
      configureAxis(area.AxisX, "x", offsetX, scaleX);
      configureAxis(area.AxisY, "f(x)", offsetY, scaleY);
      foreach (var sample in samples) addPoint(0, sample.Key, sample.Value);
    }

    private void addPoint(int seriesIndex, double point, double value) {
      int pointIndex;

      pointIndex = functionChart.Series[seriesIndex].Points.AddXY(1.0 + (point - offsetX) / scaleX, (value - offsetY) / scaleY);
      functionChart.Series[seriesIndex].Points[pointIndex].ToolTip = "x = " + point.ToString("R")
        + "; f(x) = " + value.ToString("R");
    }

    private void showStep() {
      int pointIndex;
      double point;
      Iteration step;

      if (method == null) {
        return;
      }
      functionChart.Series[1].Points.Clear();
      functionChart.Series[2].Points.Clear();
      functionChart.Series[3].Points.Clear();
      for (pointIndex = 0; pointIndex <= currentStep; pointIndex++) {
        point = method.points[pointIndex];
        if (point >= offsetX && point <= visibleRight) addPoint(1, point, method.steps[pointIndex].value);
      }
      point = method.points[currentStep];
      step = method.steps[currentStep];
      addPoint(2, point, step.value);
      if (currentStep == method.points.Count - 1) {
        addPoint(3, method.minimumX, method.minimumY);
      }
      stepLabel.Text = "Шаг " + currentStep + " из " + (method.points.Count - 1)
        + ": x = " + point.ToString("R") + ";  f(x) = " + step.value.ToString("R")
        + ".  " + step.kind + ".\n"
        + "Оценка по отрезку: R = " + step.errorBound.ToString("G6") + ";  e = " + method.accuracy.ToString("G6") + ".";
      updatingSteps = true;
      stepsList.SelectedIndex = currentStep;
      updatingSteps = false;
      firstItem.Enabled = currentStep > 0;
      previousItem.Enabled = currentStep > 0;
      nextItem.Enabled = currentStep < method.points.Count - 1;
      lastItem.Enabled = currentStep < method.points.Count - 1;
    }

    private void clearResult() {
      int seriesIndex;

      zoomItem.Checked = false;
      zoomItem.Enabled = false;
      method = null;
      formula = null;
      currentStep = 0;
      for (seriesIndex = 0; seriesIndex < functionChart.Series.Count; seriesIndex++) {
        functionChart.Series[seriesIndex].Points.Clear();
      }
      foreach (Axis axis in functionChart.ChartAreas[0].Axes) {
        axis.CustomLabels.Clear();
        axis.Minimum = double.NaN;
        axis.Maximum = double.NaN;
        axis.Interval = 0;
        axis.IntervalOffset = 0;
      }
      functionChart.ChartAreas[0].AxisX.Title = "x";
      functionChart.ChartAreas[0].AxisY.Title = "f(x)";
      stepsList.Items.Clear();
      resultLabel.Text = "Результат появится после расчёта.";
      stepLabel.Text = "Шаги ещё не рассчитаны.";
      firstItem.Enabled = false;
      previousItem.Enabled = false;
      nextItem.Enabled = false;
      lastItem.Enabled = false;
    }

    private void inputChanged(object sender, EventArgs eventArgs) {
      clearResult();
    }

    private void clearClick(object sender, EventArgs eventArgs) {
      formulaBox.Clear();
      leftBox.Clear();
      rightBox.Clear();
      accuracyBox.Clear();
      clearResult();
      formulaBox.Focus();
    }

    private void navigate() {
      if (zoomItem.Checked) refreshGraph();
      else showStep();
    }

    private void firstClick(object sender, EventArgs eventArgs) {
      if (method == null) {
        return;
      }
      currentStep = 0;
      navigate();
    }

    private void previousClick(object sender, EventArgs eventArgs) {
      if (method != null && currentStep > 0) {
        currentStep--;
        navigate();
      }
    }

    private void nextClick(object sender, EventArgs eventArgs) {
      if (method != null && currentStep < method.points.Count - 1) {
        currentStep++;
        navigate();
      }
    }

    private void lastClick(object sender, EventArgs eventArgs) {
      if (method == null) {
        return;
      }
      currentStep = method.points.Count - 1;
      navigate();
    }

    private void stepSelected(object sender, EventArgs eventArgs) {
      if (!updatingSteps && method != null && stepsList.SelectedIndex >= 0) {
        currentStep = stepsList.SelectedIndex;
        navigate();
      }
    }

    private void helpClick(object sender, EventArgs eventArgs) {
      MessageBox.Show(this,
        "Метод Ньютона: x(next) = x - f'(x) / f''(x).\n"
        + "Производные вычисляются по правилам дифференцирования. Неудачный шаг заменяется делением интервала пополам.\n\n"
        + "Функция должна быть гладкой и определённой на всём [a, b]. "
        + "Выберите интервал вокруг внутреннего локального минимума. "
        + "При нескольких минимумах результат зависит от начальной точки; глобальный минимум не ищется.\n\n"
        + "Точность проверяется по R = max(x-L, U-x) <= e на отрезке со сменой знака производной с минуса на плюс. "
        + "Это численная оценка в double при гладкости функции. Минимум на границе подписывается отдельно.\n\n"
        + "Пример: (x - 2)^2 + 1; a = -5; b = 5; e = 0,0001.\n"
        + "Умножение записывается явно: 2*x. Степень: x^2. "
        + "ln — натуральный логарифм, log — десятичный. Углы в радианах.\n"
        + "Числа принимаются с точкой или запятой, например 0.01 и 0,01.\n\n"
        + "«Приблизить шаг» показывает окрестность текущей точки. Повторное нажатие возвращает весь интервал.\n"
        + "После расчёта выберите «К началу» и «Следующий шаг» либо строку в истории справа.",
        "Справка", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
  }
}
