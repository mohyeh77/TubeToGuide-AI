<div align="center">

# 🎬 TubeToGuide...

### Turn YouTube videos into structured, timestamp-aware AI study guides

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&amp;logoColor=white)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-11.3-8B5CF6?logo=avalonia&amp;logoColor=white)](https://avaloniaui.net/)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](https://www.gnu.org/licenses/gpl-3.0)
[![YouTube](https://img.shields.io/badge/YouTube-Captions-FF0000?logo=youtube&amp;logoColor=white)](https://www.youtube.com/)
[![AI](https://img.shields.io/badge/AI-Gemini%20%7C%20OpenAI%20%7C%20OpenRouter-16A34A)](https://openrouter.ai/)

**العربية** | [English](#english)

</div>

---

# العربية

## 📌 فكرة المشروع

تحويل المحتوى المرئي إلى دليل تعليمي مشروح مزود ببعض اللقطات الهامة كقصور تضاف إلى المحتوى التعليمي، مع إضافة التوقيتات الهامة في الفيديو إلى الدليل في موضعها المناسب للشرح للرجوع إليها كمرجع.

المشروع لا يرسل النص الخام الطويل مباشرة إلى الذكاء الاصطناعي فقط. أولًا ينظف الترجمة ويزيل التكرار ويكوّن فقرات ذكية ويحافظ على علامات الوقت، ثم يرسل النص المعدل إلى مزود الذكاء الاصطناعي.

> الهدف: تقليل التكرار، تحسين ترتيب المعلومات، الحفاظ على التوقيت، وإعطاء الذكاء الاصطناعي نصًا أوضح وأسهل للفهم.

---

## ✨ المميزات

<table>
  <tr>
    <td width="50%">

### 🧠 معالجة النص بشكلي تقني

- تنظيف HTML والرموز والإشارات الصوتية.
- إزالة النص المكرر.
- إزالة حلقات الترجمة شبه المتكررة.
- تكوين فقرات حسب الجمل والأحرف وموضوع الكلام.
- الحفاظ على علامات `[TIMESTAMP: HH:MM:SS]`.

    </td>
    <td width="50%">

### 🤖 مزودو ذكاء اصطناعي

- Google Gemini.
- OpenAI.
- OpenRouter.
- Custom / Groq / Ollama.
- اختيار نموذج من الكتالوج عندما يكون متاحًا.

    </td>
  </tr>
  <tr>
    <td width="50%">

### 🖼️ إطارات من الفيديو

- يضع الذكاء الاصطناعي `[CAPTURE_FRAME: HH:MM:SS | Description]`.
- يقرأ المشروع هذه العلامات ويستخرج الإطار.
- يستخدم أعلى جودة فيديو متاحة.
- يحافظ على وصف الإطار في دليل الدراسة.

    </td>
    <td width="50%">

### 📚 دليل دراسة كامل

- جدول محتويات.
- شرح مفصل وأمثلة.
- أكواد وMermaid diagrams.
- اختبارات معرفة وإجابات.
- قاموس مصطلحات.
- تصدير Markdown وHTML.

    </td>
  </tr>
  <tr>
    <td width="50%">

### 📂 اختيار مجلد الإخراج

- زر **Browse** بجانب حقل مجلد الإخراج.
- اختيار المجلد من نافذة النظام.
- عدم الحاجة لكتابة المسار يدويًا.

    </td>
    <td width="50%">

### 📊 تقدم التنزيل

- شريط تقدم يظهر بعد قسم Execution Log.
- يتابع تنزيل أعلى جودة فيديو متاحة.
- يدعم القيم 0–1 أو 0–100.
- يختفي عند انتهاء العملية أو إلغائها.

    </td>
  </tr>
</table>

---

## 🏗️ مخطط المشروع

<div align="center">

![Project architecture](docs/assets/project-architecture.svg)

</div>

المخطط مصدره من بنية المشروع الحالية، وملف المصدر هو:

- [`docs/assets/project-architecture.svg`](docs/assets/project-architecture.svg)

---

## 🔄 كيف تعمل العملية؟

```mermaid
flowchart LR
    Y[YouTube Video] --> C[Download captions]
    C --> T[Clean captions]
    T --> D[Remove duplicate loops]
    D --> S[Smart local paragraph processor]
    S --> P[Timestamp-aware transcript]
    P --> AI[AI study guide generator]
    AI --> F[Capture frames]
    F --> O[Markdown + HTML output]
```

1. يجلب المشروع بيانات الفيديو ولغات الترجمة.
2. ينزل الترجمة المختارة.
3. ينظف النص ويزيل التكرار.
4. المعالج الذكي ينشئ فقرات ويحافظ على علامات الوقت.
5. الذكاء الاصطناعي ينشئ دليل الدراسة.
6. المشروع يقرأ علامات الإطارات ويستخرج الصور المطلوبة.
7. تصدير Markdown وHTML إلى مجلد الإخراج.

---

## 🧩 مشاريع ومكونات داخل المشروع

| المكون | الوظيفة |
|---|---|
| `Services/TranscriptService.cs` | جلب الترجمة وتنظيفها وإرسالها للمعالج الذكي |
| `SmartTranscriptProcessor` | معالجة محلية للفقرات والتكرار والعلامات الزمنية |
| `Services/AI` | مزودو Gemini وOpenAI وOpenRouter |
| `Services/MediaProcessorService.cs` | تنزيل الفيديو واستخراج الإطارات |
| `Services/ExportService.cs` | تصدير Markdown وHTML |
| `ViewModels/MainWindowViewModel.cs` | إدارة واجهة المستخدم وWorkflow |
| `Views/MainWindow.axaml` | واجهة Avalonia |

---

## 🛠️ التقنيات

<div align="center">

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&amp;logoColor=white)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-11.3-8B5CF6?logo=avalonia&amp;logoColor=white)](https://avaloniaui.net/)
[![C#](https://img.shields.io/badge/C%23-Preview-239120?logo=csharp&amp;logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![FFmpeg](https://img.shields.io/badge/FFmpeg-Video%20Processing-007808?logo=ffmpeg&amp;logoColor=white)](https://ffmpeg.org/)
[![YouTube](https://img.shields.io/badge/YouTube-Explode-FF0000?logo=youtube&amp;logoColor=white)](https://github.com/Tyrrrz/YoutubeExplode)

</div>

- C# / .NET 11.
- Avalonia UI.
- CommunityToolkit.Mvvm.
- YoutubeExplode.
- YoutubeExplode.Converter.
- FFmpegCore / FFprobe.
- Markdig.
- Gemini / OpenAI-compatible APIs.

---

## 🚀 التشغيل

### المتطلبات

- .NET 11 SDK.
- FFmpeg وFFprobe متاحان في PATH.
- مفتاح API لمزود الذكاء الاصطناعي الذي ستستخدمه.
- اتصال إنترنت لجلب بيانات YouTube والترجمة.

### البناء

```bash
dotnet restore YouTubeStudyGuide.slnx
dotnet build YouTubeStudyGuide.slnx
```

### التشغيل

```bash
dotnet run --project YouTubeStudyGuide.csproj
```

---

## ⚙️ الاستخدام

1. ضع رابط YouTube.
2. اضغط **Fetch Info**.
3. اختر لغة الترجمة.
4. اختر مزود الذكاء الاصطناعي والنموذج.
5. أدخل مفتاح API.
6. اختر مجلد الإخراج باستخدام **Browse** أو اكتبه يدويًا.
7. فعّل استخراج النص أو إنشاء دليل الدراسة أو حفظ الفيديو.
8. اضغط **Generate Study Guide**.
9. راقب Execution Log وشريط تقدم التنزيل.
10. افتح Markdown أوHTML بعد اكتمال العملية.

---

## 🧠 لماذا المعالجة المحلية؟

المعالجة المحلية تمنع إرسال التكرار الطويل إلى الذكاء الاصطناعي، وتمنح النظام:

- عددًا أقل من الرموز المكررة.
- فقرات أوضح.
- علامات وقت محفوظة.
- استقرارًا أكبر عند الترجمة التلقائية.
- فصلًا واضحًا بين تنظيف النص وإنتاج الدليل.

لكن المعالجة المحلية لا تلخص المعلومات بطريقة دلالية. هي تنظف وتزيل التكرار الآمن فقط، ولا تحذف مفهومًا مهمًا تلقائيًا.

---

## 📜 الترخيص

المشروع مرخص حاليًا تحت:

**GNU General Public License v3.0**

الرخصة الرسمية:

- https://www.gnu.org/licenses/gpl-3.0
- https://choosealicense.com/licenses/gpl-3.0/
- https://github.com/github/choosealicense.com/blob/main/_licenses/gpl-3.0.txt

مهم:

- GPL-3.0 يسمح بالتعديل والتوزيع والاستخدام التجاري.
- GPL-3.0 لا يمنع البيع أو الاشتراك أو SaaS أو الاستفادة المالية.
- إذا كان هدفك منع أي استفادة مالية إلا باتفاق معك، فGPL-3.0 ليس الترخيص النهائي المناسب.
- في هذه الحالة يلزم ترخيص مخصص أو رخصة NonCommercial، وليس ترخيصًا من قائمة GitHub الرسمية.

---

## 🖼️ مصادر الصور والأيقونات

| العنصر | المصدر |
|---|---|
| مخطط المعمارية | [`docs/assets/project-architecture.svg`](docs/assets/project-architecture.svg) — أنشئ لهذا المشروع من بنية المشروع الحالية |
| Shields badges | https://shields.io/ |
| .NET badge source | https://dotnet.microsoft.com/ |
| Avalonia badge source | https://avaloniaui.net/ |
| YouTube badge source | https://www.youtube.com/ |
| FFmpeg badge source | https://ffmpeg.org/ |
| YoutubeExplode source | https://github.com/Tyrrrz/YoutubeExplode |
| C# documentation | https://learn.microsoft.com/dotnet/csharp/ |
| OpenRouter source | https://openrouter.ai/ |
| GPL-3.0 source | https://www.gnu.org/licenses/gpl-3.0 |

---

<a id="english"></a>

# English

## 📌 Project Idea

**TubeToGuide AI** is an Avalonia / .NET 11 desktop application that turns YouTube videos into structured, educational AI-generated study guides.

The application does not send the complete raw caption text directly to AI. It first cleans captions, removes duplicate loops, creates smart paragraphs, and preserves timestamp markers, then sends the processed text to the selected AI provider.

> Goal: reduce repetition, improve information order, preserve video timing, and give the AI clearer text to process.

---

## ✨ Features

<table>
  <tr>
    <td width="50%">

### 🧠 Smart Transcript Processing

- Clean HTML, symbols, and sound annotations.
- Remove exact duplicate captions.
- Remove consecutive near-duplicate caption loops.
- Create paragraphs using sentence, character, topic, and gap rules.
- Preserve `[TIMESTAMP: HH:MM:SS]` markers.

    </td>
    <td width="50%">

### 🤖 AI Providers

- Google Gemini.
- OpenAI.
- OpenRouter.
- Custom / Groq / Ollama.
- Model catalog selection when available.

    </td>
  </tr>
  <tr>
    <td width="50%">

### 🖼️ Video Frame Capture

- AI inserts `[CAPTURE_FRAME: HH:MM:SS | Description]`.
- The application reads these placeholders.
- The highest-quality video stream is downloaded.
- Frames are extracted at real transcript timestamps.

    </td>
    <td width="50%">

### 📚 Complete Study Guide

- Table of contents.
- Detailed explanations and examples.
- Code and Mermaid diagrams.
- Knowledge checks and answers.
- Glossary.
- Markdown and HTML export.

    </td>
  </tr>
  <tr>
    <td width="50%">

### 📂 Output Folder Browser

- **Browse** button beside the output directory field.
- Select a folder with the operating-system picker.
- No manual path typing required.

    </td>
    <td width="50%">

### 📊 Download Progress

- Progress bar appears after the Execution Log section.
- Tracks highest-quality video downloading.
- Supports 0–1 or 0–100 progress values.
- Disappears when the operation finishes or is cancelled.

    </td>
  </tr>
</table>

---

## 🏗️ Architecture

<div align="center">

![Project architecture](docs/assets/project-architecture.svg)

</div>

Architecture diagram source:

- [`docs/assets/project-architecture.svg`](docs/assets/project-architecture.svg)

---

## 🔄 Workflow

```mermaid
flowchart LR
    Y[YouTube Video] --> C[Download captions]
    C --> T[Clean captions]
    T --> D[Remove duplicate loops]
    D --> S[Smart local paragraph processor]
    S --> P[Timestamp-aware transcript]
    P --> AI[AI study guide generator]
    AI --> F[Capture frames]
    F --> O[Markdown + HTML output]
```

1. Fetch video information and available caption languages.
2. Download the selected caption track.
3. Clean text and remove duplicates.
4. Smart local processor creates paragraphs and preserves timestamps.
5. AI provider creates the study guide.
6. Frame placeholders are converted into real captured images.
7. Markdown and HTML are exported to the selected output folder.

---

## 🧩 Project Components

| Component | Responsibility |
|---|---|
| `Services/TranscriptService.cs` | Fetch captions, clean text, and invoke smart processing |
| `SmartTranscriptProcessor` | Local paragraph, duplicate, and timestamp processing |
| `Services/AI` | Gemini, OpenAI, and OpenRouter providers |
| `Services/MediaProcessorService.cs` | Download video and extract frames |
| `Services/ExportService.cs` | Export Markdown and HTML |
| `ViewModels/MainWindowViewModel.cs` | UI state and workflow management |
| `Views/MainWindow.axaml` | Avalonia user interface |

---

## 🛠️ Technologies

<div align="center">

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&amp;logoColor=white)](https://dotnet.microsoft.com/)
[![Avalonia](https://img.shields.io/badge/Avalonia-11.3-8B5CF6?logo=avalonia&amp;logoColor=white)](https://avaloniaui.net/)
[![C#](https://img.shields.io/badge/C%23-Preview-239120?logo=csharp&amp;logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![FFmpeg](https://img.shields.io/badge/FFmpeg-Video%20Processing-007808?logo=ffmpeg&amp;logoColor=white)](https://ffmpeg.org/)
[![YouTube](https://img.shields.io/badge/YouTube-Explode-FF0000?logo=youtube&amp;logoColor=white)](https://github.com/Tyrrrz/YoutubeExplode)

</div>

- C# / .NET 11.
- Avalonia UI.
- CommunityToolkit.Mvvm.
- YoutubeExplode.
- YoutubeExplode.Converter.
- FFmpegCore / FFprobe.
- Markdig.
- Gemini / OpenAI-compatible APIs.

---

## 🚀 Run

### Requirements

- .NET 11 SDK.
- FFmpeg and FFprobe available in PATH.
- API key for the selected AI provider.
- Internet connection for YouTube and caption retrieval.

### Build

```bash
dotnet restore YouTubeStudyGuide.slnx
dotnet build YouTubeStudyGuide.slnx
```

### Run

```bash
dotnet run --project YouTubeStudyGuide.csproj
```

---

## ⚙️ Usage

1. Paste a YouTube URL.
2. Click **Fetch Info**.
3. Select a caption language.
4. Select an AI provider and model.
5. Enter the API key.
6. Select the output folder with **Browse**, or type it manually.
7. Enable transcript export, study guide generation, or video retention.
8. Click **Generate Study Guide**.
9. Watch the Execution Log and download progress bar.
10. Open the generated Markdown or HTML guide.

---

## 🧠 Why Local Processing?

Local processing prevents repeated long caption loops from being sent to AI and provides:

- Fewer repeated tokens.
- Cleaner paragraph structure.
- Preserved timestamps.
- Better stability with auto-generated captions.
- Clear separation between text cleanup and guide generation.

Local processing does not semantically summarize or delete important concepts. It only cleans text and removes safe duplicate loops.

---

## 📜 License

This project currently uses:

**GNU General Public License v3.0**

Official sources:

- https://www.gnu.org/licenses/gpl-3.0
- https://choosealicense.com/licenses/gpl-3.0/
- https://github.com/github/choosealicense.com/blob/main/_licenses/gpl-3.0.txt

Important:

- GPL-3.0 permits modification, redistribution, and commercial use.
- GPL-3.0 does not prohibit sale, subscription, SaaS, advertising, or financial benefit.
- If your goal is to prohibit commercial use unless you agree in writing, GPL-3.0 is not the final license.
- A custom license or NonCommercial license is required for that goal; GitHub's official license list does not include a software NonCommercial license.

---

## 🖼️ Image and Icon Sources

| Item | Source |
|---|---|
| Architecture diagram | [`docs/assets/project-architecture.svg`](docs/assets/project-architecture.svg) — created for this repository from the current architecture |
| Shields badges | https://shields.io/ |
| .NET badge source | https://dotnet.microsoft.com/ |
| Avalonia badge source | https://avaloniaui.net/ |
| YouTube badge source | https://www.youtube.com/ |
| FFmpeg badge source | https://ffmpeg.org/ |
| YoutubeExplode source | https://github.com/Tyrrrz/YoutubeExplode |
| C# documentation | https://learn.microsoft.com/dotnet/csharp/ |
| OpenRouter source | https://openrouter.ai/ |
| GPL-3.0 source | https://www.gnu.org/licenses/gpl-3.0 |
