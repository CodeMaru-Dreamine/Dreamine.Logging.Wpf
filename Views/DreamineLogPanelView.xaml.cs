using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Dreamine.Logging.Wpf.Views
{
    /// <summary>
    /// \if KO
    /// <para>Dreamine 로그 패널의 WPF 상호 작용 논리를 제공합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Provides WPF interaction logic for the Dreamine log panel.</para>
    /// \endif
    /// </summary>
    public partial class DreamineLogPanelView : UserControl
    {
        /// <summary>
        /// \if KO
        /// <para><see cref="DreamineLogPanelView"/>의 새 인스턴스를 초기화합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Initializes a new instance of <see cref="DreamineLogPanelView"/>.</para>
        /// \endif
        /// </summary>
        public DreamineLogPanelView()
        {
            InitializeComponent();
        }
    }
}
