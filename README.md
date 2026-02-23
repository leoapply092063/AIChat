US-en text on top followed by BR-pt 

# Screen Watcher AI Assistant 

## Project Overview

Screen Watcher AI Assistant is a Windows desktop application built with WPF and C#. The app is meant to attend people looking to improve its produtivy by reducing the time it takes to copy and paste screenshots in the chat interface or writing a prompt in the text field.

Screen Watcher AI Chat does this by automatically sending API request while you work on your computer whiles seeing what oyu have being working on your screen.

This app contains a chat interface and its AI is powered by Google's Gemini. The application features automatic screen screenshot to mimic a screen recorder, enabling context-aware assistance by capturing and analyzing user activity in real-time.

### How to run

### Prerequisites
- Windows 10/11
- .NET 8.0 SDK or Runtime
- Google Gemini API key


### Note: 
Obtain a Google Gemini API key from [Google AI Studio](https://makersuite.google.com/app/apikey) and set it as an environment variable before launching.


1. **Set Environment Variable**
   ```powershell or cmd  # Option 1: GEMINI_API_KEY
   setx GEMINI_API_KEY "your-api-key-here"
   
   # Option 2: AI_API_KEY (alternative)
   setx AI_API_KEY "your-api-key-here"
   ```
After setting the API key, then run this command in a terminal open with the app folder as directory
2. **Build the Application**
   
   dotnet build
   ```

3. **Run the Application**
   
   dotnet run
   ```

##Features

- **AI-Powered Conversations**: Interactive chat interface using Google Gemini 2.5 Flash API for intelligent responses
- **Automatic Screen Monitoring**: Background screenshot capture (every 5 seconds) with a timer logic which pauses when app is focused or user is typing
- **Conversation Management**: Persistent storage with automatic title generation from first message
- **Custom Window Controls**: Frameless, always-on-top window with custom title bar, drag, resize, and minimize/maximize functionality
- **Batch Processing**: Screenshots collected in batches of 5 before AI analysis for contextual assistance
- **Responsive UI**: Dynamic thumbnail sizing (60-120px) based on window dimensions

### Project Structure

```
AIChat/
├── Models/              
│   ├── Conversation.cs  # Conversation entity with messages
│   └── Message.cs       # Message entity with text and image support
├── Services/            
│   ├── AIChatService.cs         # Gemini API integration
│   ├── ConversationStorage.cs   # JSON-based persistence
│   └── ScreenshotService.cs     # Screen capture functionality
├── MainWindow.xaml      # UI layout definition
├── MainWindow.xaml.cs   # Code-behind and event handlers
├── Styles.xaml          # Application-wide styling
└── App.xaml             # Application entry point
```

## Project Structure

### Models

**Conversation.cs**
- Conversation entity with unique identifier, title, timestamps, and message collection
- Automatic title generation from first message content

**Message.cs**
- Message entity with text content, user/AI role, and timestamps
- Single and multiple image attachment support
- MIME type tracking for image format handling

### Services

**AIChatService.cs**
- HTTP communication with Gemini API and request/response serialization
- Error handling for rate limits and API failures
- Image-to-base64 conversion and multi-modal content payload construction

**ConversationStorage.cs**
- JSON-based persistence layer with CRUD operations
- Stores conversations in `%LocalAppData%\AIChat\conversations.json`

**ScreenshotService.cs**
- Full-screen capture using Windows API (`Graphics.CopyFromScreen()`)
- Converts to base64-encoded PNG format

### UI Components

**MainWindow.xaml.cs**
- Main window with custom controls and auto-screenshot timer
- Custom window dragging and resizing via Win32 API

**ViewModels**
- `MessageViewModel`: UI representation of messages with alignment and image display
- `PendingImage`: Observable model for image thumbnails with dynamic sizing


### Usage

### Resume:

1. **Starting the Application**: Window appears at bottom-left in always-on-top mode
2. **Automatic Screen Vigilance**: After you start the app, the program start waiting you unfocus the App's window so it start to take screenshots of your screen
2. **Manual Interaction**: Type messages and press Enter to send it to API
3. **Image Attachments**: Click attachment button (📎); multiple images supported
4. **Conversation Management**: Use "New Conversation" button or select from sidebar to switch between conversations
5. **Window Controls**: Drag title bar to move; use edge/corner handles to resize; minimize/maximize/close via title bar buttons

## Technical Implementation Details

### Screenshot Automation

Capture logic: screenshots are taken every 5 seconds only when the user is not typing and the app is not focused. Screenshots are batched (5 per batch) and sent to AI with a contextual prompt requesting assistance or tips based on observed activity.

###Image Handling

Works best with PNG images. Images are converted to base64 for API transmission and stored in conversation JSON. Thumbnails are dynamically sized (60-120px) based on window dimensions.

###API Integration

Uses Google Gemini 2.5 Flash API endpoint with multi-modal content (text + inline image data). Implements specific error handling for rate limits (429) with retry delay extraction from error responses.

### Data Persistence

Conversations stored as JSON in `%LocalAppData%\AIChat\conversations.json`. Updates are in-place when messages are added. Maintains backward compatibility with both single-image and multi-image message formats.

###Code Technical Breakdown

Conversation.cs(file)

Conversation(class)

Contain all properties of the conversation instances.

Message.cs(file)
Message(class)
Contain all properties of the messages instances.

AIChatService(file)
AIChatService (class):

Responsible for setting up the API keys, sending requests for Gemini, serialize the image to JSON,

Methods:

AIChatService(constructor): Get the API key in the environment variables, create a HttpClient instance for handling asynchronous calls
SendMessageAsync: Creates the api url to send a request to HTTP endpoints, triggers the BuildContents, creates the request, then converts it to JSON; sends it to the Gemini API. After this, it checks for errors and returns the response’s text or the error message.

BuildContents: Creates the message’s body with its content and images.

ConvertImageToBase64: Convert Image from binary to Base64

GetMimeType: Set the specific Mime Type for each image type before it is stored.
ConversationStorage(class)
Creates the directory where images and messages are going to be stored, loads the conversation, saves it, or deletes it.

Methods:

ConversationStorage: Create the directory where conversations, messages, and images are going to be saved.

LoadConversations: Transform to a string all the content stored in the file created by ConversationStorage, then return the deserialized object. If gone wrong, it creates a new Conversations list.

SaveConversations: Serialize everything in the conversations listBox and store it
in the storage file.

SaveConversation: Add a new conversation or update a conversation to conversations list.
 ScreenshotService(Class)

Capture the screenshots of the screen, and convert it base 64 screen.

Methods
CaptureScreenshot: Get a screenshot from the screen and save it as a bitmap array.

CaptureScreenshotAsBase64: Convert the screenshot to base 64 so it can be send to API. 
 AIChat.csproj(xaml file)
Include the packages to perform serialization, displaying, and resizing images. It also performs a cleaning of old temporary files.

App.xaml(file)

Define a global style and a converter for bindings


 App.xaml.cs(file)

Start the application

MainWindow.xaml(file)

 Contain the grid structure with each row and column, some style,  do bindings and stack features.

MainWindow.xaml.cs(file)
MainWindow(class)

Stores all variable and configuration that are going to be used throughout the program

methods

MainWindow(constructor)

InitializeComponent: Triggers the API URL, the storage directory creation,  a new conversation, the autoscreenshot, and the focusing trigger.

 Window_Loaded: Set the window in the bottom left while ensuring it isn’t off-screen.

InitializeAutoScreenshot: Starts the screenshot timer and the screenshots cycle.

ScreenshotTimer_Tick: Responsible for creating a batch of 5 images and send then to Gemini
SendScreenshotBatch: Make the batch of images attrached to a message with a prompt, display them on the chat.

MainWindow_SizedChanged: Triggers the thumbnail size change.

UpdateThumbnailSize: Triggers the calculus of the thumbnail size while applying it to each image.
MessageTextBox_PasteExecuted: Triggers the Checking of the clipboard

CheckClipboardForImage: Check if there is an image or a list of images in the clipboard, add the image or list to AddImageFromBtimapSource method.

LoadConversation: Order the conversations by the order in which they were updated.

CreateNewConversation: Creates a new conversation while clearing the current chat.

UpdateThumbnailVisibility: Change the thumbnail display field from visible to collapsed after checking if there is pending images.

CalculateThumbnailSize: Change the thumbnail size based on the current window aspect ratio.
ConversationsListBoc_SelectionChanged: Triggers the DisplayMessages based on the conversation selected.

DisplayMessages: Triggers the LoadImageFromBase64 and creates an object to store all the message’s data.

LoadImageFromBase64: Converts to base 64 string to bitmap.

SendButon_Click: Triggers SendMessage.

MessageTextBox_PreviewKeyDown:

Prevents the enter key to send message when typed together with the shift key, then send message once only the enter key is pressed.

SendMessage: Create a message object to send it to the API. Then it displays the message in the chat.

UpdateConversationTitle: Change the conversation title based on the first 30 characters.

UpdateStatusTextBlock: Change the status text box with the preset messages.

UpdateStatusBasedOnState: Set a message to be used when the window is focused and another when it isn’t focused.

ScrollToBottom Scroll chat view to bottom. 

AddImageFromFile: Pipeline to convert an image from bytes to bitmap. Then it triggers the AddPendingIMage method.

AddImageFromBitmapSource: Converts an image from Bitmap to base 64.

AddPendingImage: Creates a pending image object to send it and thumbnails.

CreateBitmapImageFromSource: Checks if the image is already in bitmap format, then creates a bitmap.

IsImageFile: Checks file extension.

RemoveThumbnail_Click: Remove the thumbnail from the pending images.



ImageButton_Click: Use a filter to hide non-image files and add the AddImageFromFile for the button functionality.

NewConversationButton_Click: Triggers the CreateNewConversation method.


CreateNewConversation: Instantiate a new conversation object.


MinimizedButton_Click: Triggers the minimized window state.

MaximizeButton_Click: Changes the corner radius of the button icon and triggers the maximized state.

UpdateWindowCornerRadius: Change the radius of the window corners.

CloseButton_Click: Close the app.


Window_MouseDown: Enables to drag the window.

ResizeTop_MouseDown: Trigger the ResizeWindow method for the top edge.

ResizeBottom_MouseDown: Trigger the ResizeWindow method for the bottom edge.

ResizeLeft_MouseDown: Trigger the ResizeWindow method for the left edge.

ResizeRight_MouseDown: Trigger the ResizeWindow method for the right edge.

ResizeTopLeft_MouseDown: Trigger the ResizeWindow method for the top left edge.

ResizeTopRight_MouseDown: Trigger the ResizeWindow method for the top right edge.

ResizeBottomLeft_MouseDown: Trigger the ResizeWindow method for the bottom left edge.

ResizeBottomRight_MouseDown: Trigger the ResizeWindow method for the bottom right edge.

ResizeWindow: Send the edge dragging to the window system command so it transforms the window size.

MessageViewModel(class)

Define the properties of a message being displayed.

PendingImage: Define the properties and method which display the images that are going to be sent.

CountToVisibilityConverter: Defines the methods to control thumbnail border visibility.

Styles.xaml(file)
Contains standard button, background, and scroll viewer style.

------------------------------------------------------------
BR-pt
# Assistente de IA Screen Watcher

## Visão Geral do Projeto

O Screen Watcher AI Assistant é um aplicativo de desktop para Windows desenvolvido com WPF e C#. O aplicativo destina-se a atender pessoas que buscam melhorar sua produtividade, reduzindo o tempo necessário para copiar e colar capturas de tela (screenshots) na interface de chat ou escrever um prompt no campo de texto.

O Screen Watcher AI Chat faz isso enviando requisições de API automaticamente enquanto você trabalha no seu computador, observando o que você está fazendo na sua tela.

Este aplicativo contém uma interface de chat e sua IA é alimentada pelo Gemini do Google. O aplicativo possui captura de tela automática para imitar um gravador de tela, permitindo assistência sensível ao contexto ao capturar e analisar a atividade do usuário em tempo real.

### Como executar

### Pré-requisitos

* Windows 10/11
* SDK ou Runtime do .NET 8.0
* Chave de API do Google Gemini

### Nota:

Obtenha uma chave de API do Google Gemini no [Google AI Studio](https://makersuite.google.com/app/apikey) e configure-a como uma variável de ambiente antes de iniciar.

1. **Configurar a Variável de Ambiente**
```powershell
# Opção 1: GEMINI_API_KEY
setx GEMINI_API_KEY "sua-chave-de-api-aqui"

# Opção 2: AI_API_KEY (alternativa)
setx AI_API_KEY "sua-chave-de-api-aqui"

```



Após configurar a chave de API, execute este comando em um terminal aberto com a pasta do aplicativo como diretório:

2. **Compilar a Aplicação**
```powershell
dotnet build

```


3. **Executar a Aplicação**
```powershell
dotnet run

```



## Funcionalidades

* **Conversas baseadas em IA**: Interface de chat interativa usando a API Google Gemini 2.5 Flash para respostas inteligentes.
* **Monitoramento Automático de Tela**: Captura de tela em segundo plano (a cada 5 segundos) com uma lógica de temporizador que pausa quando o aplicativo está em foco ou o usuário está digitando.
* **Gerenciamento de Conversas**: Armazenamento persistente com geração automática de título a partir da primeira mensagem.
* **Controles de Janela Personalizados**: Janela sem bordas (*frameless*), sempre no topo (*always-on-top*), com barra de título personalizada e funcionalidades de arrastar, redimensionar e minimizar/maximizar.
* **Processamento em Lote (Batch Processing)**: Capturas de tela coletadas em lotes de 5 antes da análise da IA para assistência contextual.
* **Interface Responsiva**: Dimensionamento dinâmico de miniaturas (60-120px) com base nas dimensões da janela.

### Estrutura do Projeto

```text
AIChat/
├── Models/              
│   ├── Conversation.cs  # Entidade de conversa com mensagens
│   └── Message.cs       # Entidade de mensagem com suporte a texto e imagem
├── Services/            
│   ├── AIChatService.cs         # Integração com a API Gemini
│   ├── ConversationStorage.cs   # Persistência baseada em JSON
│   └── ScreenshotService.cs     # Funcionalidade de captura de tela
├── MainWindow.xaml      # Definição de layout da interface do usuário (UI)
├── MainWindow.xaml.cs   # Code-behind e manipuladores de eventos
├── Styles.xaml          # Estilização global da aplicação
└── App.xaml             # Ponto de entrada da aplicação

```

## Estrutura do Projeto (Detalhada)

### Modelos (Models)

**Conversation.cs**

* Entidade de conversa com identificador único, título, carimbos de data/hora (*timestamps*) e coleção de mensagens.
* Geração automática de título a partir do conteúdo da primeira mensagem.

**Message.cs**

* Entidade de mensagem com conteúdo de texto, função (*role*) de usuário/IA e carimbos de data/hora.
* Suporte a anexo de imagem única e múltiplas imagens.
* Rastreamento de tipo MIME para manipulação do formato da imagem.

### Serviços (Services)

**AIChatService.cs**

* Comunicação HTTP com a API Gemini e serialização de requisição/resposta.
* Tratamento de erros para limites de taxa (*rate limits*) e falhas da API.
* Conversão de imagem para base64 e construção de payload de conteúdo multimodal.

**ConversationStorage.cs**

* Camada de persistência baseada em JSON com operações CRUD.
* Armazena conversas em `%LocalAppData%\AIChat\conversations.json`.

**ScreenshotService.cs**

* Captura de tela cheia usando a API do Windows (`Graphics.CopyFromScreen()`).
* Converte para o formato PNG codificado em base64.

### Componentes de UI

**MainWindow.xaml.cs**

* Janela principal com controles personalizados e temporizador de captura de tela automática.
* Arrastar e redimensionar janela personalizada via API Win32.

**ViewModels**

* `MessageViewModel`: Representação de interface de usuário das mensagens com alinhamento e exibição de imagem.
* `PendingImage`: Modelo observável para miniaturas de imagens com dimensionamento dinâmico.

### Uso

### Resumo:

1. **Iniciando a Aplicação**: A janela aparece no canto inferior esquerdo no modo sempre no topo (*always-on-top*).
2. **Vigilância Automática de Tela**: Após iniciar o aplicativo, o programa começa a esperar que você tire o foco da janela do App para começar a tirar capturas da sua tela.
3. **Interação Manual**: Digite mensagens e pressione Enter para enviá-las para a API.
4. **Anexos de Imagem**: Clique no botão de anexo (📎); há suporte para múltiplas imagens.
5. **Gerenciamento de Conversas**: Use o botão "Nova Conversa" (New Conversation) ou selecione na barra lateral para alternar entre as conversas.
6. **Controles da Janela**: Arraste a barra de título para mover; use as alças de borda/canto para redimensionar; minimize/maximize/feche usando os botões da barra de título.

## Detalhes Técnicos de Implementação

### Automação de Capturas de Tela

Lógica de captura: as capturas de tela são feitas a cada 5 segundos apenas quando o usuário não está digitando e o aplicativo não está em foco. As capturas de tela são agrupadas em lotes (5 por lote) e enviadas para a IA com um prompt contextual solicitando assistência ou dicas com base na atividade observada.

### Manipulação de Imagens

Funciona melhor com imagens PNG. As imagens são convertidas para base64 para transmissão da API e armazenadas no JSON da conversa. As miniaturas são dimensionadas dinamicamente (60-120px) com base nas dimensões da janela.

### Integração com a API

Usa o endpoint da API Google Gemini 2.5 Flash com conteúdo multimodal (texto + dados de imagem *inline*). Implementa tratamento de erros específico para limites de taxa (429) com extração de atraso de nova tentativa (*retry delay*) a partir das respostas de erro.

### Persistência de Dados

Conversas armazenadas como JSON em `%LocalAppData%\AIChat\conversations.json`. As atualizações são feitas no local (*in-place*) quando mensagens são adicionadas. Mantém compatibilidade com versões anteriores (*backward compatibility*) para formatos de mensagem de imagem única e múltiplas imagens.

Conversation.cs(arquivo)

Conversation(classe)

Contém todas as propriedades das instanciações das conversas.

Message.cs(arquivo)
Message(classe)
Contém todas as propriedades das instanciações das mensagens.

AIChatService(arquivo)
 Metodos
AIChatService (construtor): Obtém a chave de API nas variáveis de ambiente e cria uma instância de HttpClient para lidar com chamadas assíncronas.

SendMessageAsync: Cria a URL da API para enviar uma requisição aos endpoints HTTP, aciona o BuildContents, cria a requisição e a converte para JSON; em seguida, envia para a API do Gemini. Após isso, verifica se há erros e retorna o texto da resposta ou a mensagem de erro.

BuildContents: Cria o corpo das mensagens com seu conteúdo e imagens.

ConvertImageToBase64: Converte a imagem de binário (bytes) para Base64.

GetMimeType: Define o Mime Type (tipo de mídia) específico para cada tipo de imagem antes dela ser armazenada.

ConversationStorage(arquivo)
ConversationStorage(classe)
Cria o diretório onde as imagens e mensagens serão armazenadas; também carrega, salva ou exclui conversas.
Métodos
•	ConversationStorage:
Cria o diretório onde conversas, mensagens e imagens serão salvas.
•	LoadConversations:
Transforma em string todo o conteúdo armazenado no arquivo criado pelo ConversationStorage e retorna o objeto desserializado. Se algo der errado, cria uma nova lista de conversas.
•	SaveConversations:
Serializa tudo na lista de conversas e armazena no arquivo de armazenamento.
•	SaveConversation: Adiciona uma nova conversa ou atualiza uma conversa existente na lista de conversas.

ScreenshotService(arquivo)
ScreenshotService(classe)

Captura imagens da tela e as converte para Base64.
Métodos:
•	CaptureScreenshot: Obtém uma captura da tela e a salva como um array de bitmap.
•	CaptureScreenshotAsBase64: Converte a captura de tela para Base64 para que possa ser enviada à API.
AIChat.csproj (Arquivo de projeto): 
Inclui os pacotes necessários para realizar a serialização, exibição e redimensionamento de imagens. Também realiza a limpeza de arquivos temporários antigos.
App.xaml(arquivo): 
Define um estilo global e um conversor para os bindings (associações de dados).
App.xaml.cs(arquivo): 
Inicia a aplicação.
MainWindow.xaml(arquivo):
 Contém a estrutura de grid com cada linha e coluna, alguns estilos, realiza os bindings e agrupa funcionalidades de interface (stack features).

MainWindow.xaml.cs(arquivo)
MainWindow (classe)
Armazena todas as variáveis e configurações que serão usadas em todo o programa.
Métodos:
•	MainWindow(Construtor)
•	InitializeComponent: Aciona a configuração da URL da API, a criação do diretório de armazenamento, uma nova conversa, a captura automática de tela (autoscreenshot) e o gatilho de foco (focusing trigger).
•	Window_Loaded: Posiciona a janela no canto inferior esquerdo, garantindo que ela não fique fora da tela.
•	InitializeAutoScreenshot: Inicia o temporizador (timer) e o ciclo de capturas de tela.
•	ScreenshotTimer_Tick: Responsável por criar um lote (batch) de 5 imagens e enviá-las para o Gemini.
•	SendScreenshotBatch: Anexa o lote de imagens a uma mensagem com um prompt e as exibe no chat.
•	MainWindow_SizedChanged: Dispara a alteração do tamanho da miniatura (thumbnail).
•	UpdateThumbnailSize: Aciona o cálculo do tamanho da miniatura e o aplica a cada imagem.
•	MessageTextBox_PasteExecuted: Aciona a verificação da área de transferência (clipboard).
•	CheckClipboardForImage: Verifica se há uma imagem ou uma lista de imagens na área de transferência e adiciona essa imagem ou lista ao método AddImageFromBitmapSource.
•	LoadConversation: Ordena as conversas com base na ordem em que foram atualizadas.
•	CreateNewConversation: Cria uma nova conversa enquanto limpa o chat atual.
•	UpdateThumbnailVisibility: Altera o campo de exibição da miniatura de visível (visible) para oculto (collapsed) após verificar se há imagens pendentes.
•	CalculateThumbnailSize: Calcula e altera o tamanho da miniatura com base na proporção atual da janela (aspect ratio).
•	ConversationsListBox_SelectionChanged: Aciona o DisplayMessages com base na conversa selecionada.
•	DisplayMessages: Aciona o LoadImageFromBase64 e cria um objeto para armazenar todos os dados da mensagem.
•	LoadImageFromBase64: Converte uma string Base64 para bitmap.
•	SendButton_Click: Aciona o SendMessage.
•	MessageTextBox_PreviewKeyDown: Impede que a tecla Enter envie a mensagem quando pressionada junto com a tecla Shift; a mensagem só é enviada quando apenas a tecla Enter for pressionada.
•	SendMessage: Cria um objeto de mensagem para enviá-lo à API. Em seguida, exibe a mensagem no chat.
•	UpdateConversationTitle: Altera o título da conversa com base em seus primeiros 30 caracteres.
•	UpdateStatusTextBlock: Altera a caixa de texto de status com as mensagens predefinidas.
•	UpdateStatusBasedOnState: Define uma mensagem específica para ser exibida quando a janela estiver em foco e outra para quando não estiver em foco.
•	ScrollToBottom: Rola a visualização do chat para o final (para baixo).
•	AddImageFromFile: Fluxo (pipeline) para converter uma imagem de bytes para bitmap. Em seguida, aciona o método AddPendingImage.
•	AddImageFromBitmapSource: Converte uma imagem de Bitmap para Base64.
•	AddPendingImage: Cria um objeto de imagem pendente para prepará-la para envio e criar a miniatura.
•	CreateBitmapImageFromSource: Verifica se a imagem já está no formato bitmap e, se estiver, cria um bitmap.
•	IsImageFile: Verifica a extensão do arquivo.
•	RemoveThumbnail_Click: Remove a miniatura das imagens pendentes.
•	ImageButton_Click: Usa um filtro para ocultar arquivos que não são imagens e adiciona o AddImageFromFile à funcionalidade do botão.
•	NewConversationButton_Click : aciona o método CreateNewConversation.
•	CreateNewConversation: instancia uma nova conversa.
•	MinimizedButton_Click: Aciona o estado de janela minimizada.
•	MaximizeButton_Click: Altera o raio do canto (corner radius) do ícone do botão e aciona o estado de janela maximizada.
•	UpdateWindowCornerRadius: Altera o raio de arredondamento dos cantos da janela.
•	CloseButton_Click: Fecha o aplicativo.
•	Window_MouseDown: Permite arrastar a janela pela tela.
•	ResizeTop_MouseDown:
Dispara ResizeWindow para a borda superior.

•	ResizeBottom_MouseDown:
Dispara ResizeWindow para a borda inferior.

•	ResizeLeft_MouseDown:
Dispara ResizeWindow para a borda esquerda.

•	ResizeRight_MouseDown:
Dispara ResizeWindow para a borda direita.

•	ResizeTopLeft_MouseDown:
Dispara ResizeWindow para o canto superior esquerdo.

•	ResizeTopRight_MouseDown:
Dispara ResizeWindow para o canto superior direito.

•	ResizeBottomLeft_MouseDown:
Dispara ResizeWindow para o canto inferior esquerdo.

•	ResizeBottomRight_MouseDown:
Dispara ResizeWindow para o canto inferior direito.

Classe MessageViewModel: Define as propriedades de uma mensagem que está sendo exibida.

Classe PendingImage: Define as propriedades e métodos responsáveis por exibir as imagens que estão na fila para serem enviadas.

Classe CountToVisibilityConverter: Define os métodos para controlar a visibilidade das bordas das miniaturas (thumbnails).

Styles.xaml(arquivo)
Contém o estilo padrão dos botões, background e do scroll viewer.


