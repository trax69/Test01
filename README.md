# RabbitMessageMigration

Herramienta de consola en .NET que mueve los mensajes de una o varias colas de un RabbitMQ (origen) a las colas del mismo nombre en otro (destino). Un mensaje solo se borra del origen cuando el destino confirma que lo ha recibido.

## Requisitos

- SDK de .NET 10.
- Acceso por AMQP (sin TLS) a los dos brokers.
- Docker, solo para los tests de integración y para probar la herramienta en local.

## Cómo se usa

1. Comprueba que las colas que quieres migrar **ya existen en el destino**, con el mismo nombre. La herramienta no las crea.
2. Desde la raíz del repositorio, ejecuta:

   ```powershell
   dotnet run --project src/RabbitMessageMigration.Console
   ```

3. Contesta las preguntas, primero las del origen y después las del destino:

   | Dato | Valores admitidos |
   |---|---|
   | Host | obligatorio |
   | Puerto | número entre 1 y 65535 (el habitual de AMQP es 5672) |
   | Usuario | obligatorio |
   | Contraseña | obligatoria |
   | Vhost | vacío para usar `/`; no puede ser solo espacios |
   | Colas | uno o varios nombres separados por comas, sin vacíos ni repetidos |

   Si un dato no es válido, se avisa y se vuelve a preguntar solo ese dato. Si el origen y el destino son el mismo broker (mismo host, puerto y vhost), se muestra un error y el programa termina.

Ejemplo, en el que la cola `facturas` no existe en el destino:

```text
Origen - Host: 127.0.0.1
Origen - Puerto: 5672
Origen - Usuario: guest
Origen - Contraseña: guest
Origen - Vhost (vacío = /):
Destino - Host: 127.0.0.1
Destino - Puerto: 5673
Destino - Usuario: guest
Destino - Contraseña: guest
Destino - Vhost (vacío = /):
Colas (separadas por comas): pedidos,facturas
pedidos: 3 mensajes migrados
facturas: 0 mensajes migrados
  Error: RabbitMQ devolvió el mensaje de la cola 'facturas': 312 NO_ROUTE.
Resumen: colas correctas: 1, colas con error: 1, mensajes migrados: 3
```

Las colas se migran en el orden indicado. Si una falla, se detiene esa cola y se continúa con las demás. El mensaje que falló se queda en el origen, así que se puede corregir la causa y volver a ejecutar la herramienta.

Con **Ctrl+C** durante las preguntas, el programa se cierra sin haber movido nada. Durante la migración, se termina el mensaje en curso y se detiene; los mensajes ya movidos siguen en el destino.

### Probarla en local

```powershell
docker run -d --name rabbit-origen -p 5672:5672 -p 15672:15672 rabbitmq:4-alpine
docker run -d --name rabbit-destino -p 5673:5672 -p 15673:15672 rabbitmq:4-alpine
```

Cuando hayan arrancado (unos segundos), activa la web de administración:

```powershell
docker exec rabbit-origen rabbitmq-plugins enable rabbitmq_management
docker exec rabbit-destino rabbitmq-plugins enable rabbitmq_management
```

En http://127.0.0.1:15672 (origen) y http://127.0.0.1:15673 (destino), con usuario y contraseña `guest`, se pueden crear las colas y publicar mensajes. Para borrar los contenedores:

```powershell
docker rm -f -v rabbit-origen rabbit-destino
```

## Códigos de salida

| Código | Significado |
|---|---|
| `0` | Todas las colas se migraron sin errores. |
| `1` | Alguna cola terminó con error, o la migración no se pudo ejecutar (origen y destino iguales, fallo de conexión, entrada incompleta u otro error). |
| `2` | La migración se canceló con Ctrl+C. |

## Límites conocidos

**Pueden dejar la herramienta esperando**

- Si el destino bloquea las publicaciones, por ejemplo por una alarma de memoria, la herramienta espera sin límite de tiempo la confirmación del mensaje en curso, y Ctrl+C no la interrumpe. Hay que esperar a que el broker se desbloquee o cerrar el terminal.

**Pueden duplicar mensajes**

- Si el destino confirma un mensaje pero falla la confirmación en el origen, el mensaje queda en los dos.
- Si el canal o la conexión con el destino se cierran después de que reciba el mensaje y antes de que llegue su confirmación, el mensaje vuelve al origen y puede estar también en el destino.

**Qué se migra**

- De cada cola se mueven, como máximo, tantos mensajes como había listos al empezar con ella. Los que otro consumidor tenga sin confirmar no se cuentan.
- Los mensajes llegan publicados en el exchange por defecto, con el nombre de la cola como routing key; no se conservan el exchange ni la routing key originales.
- No se copian `CorrelationId`, `ReplyTo`, `Priority`, `ContentEncoding`, `Expiration`, `Timestamp`, `Type`, `AppId` ni `UserId`. Las cabeceras con valor `null` se descartan.
- Un mensaje mayor que el tamaño máximo admitido por el destino detiene su cola.

**Uso**

- La contraseña se ve en pantalla mientras se escribe.
- No se admiten conexiones con TLS (`amqps`).
- No se pueden indicar colas con comas en el nombre ni con espacios al principio o al final.
- No se detecta que dos nombres distintos apunten al mismo broker (por ejemplo, `localhost` y `127.0.0.1`).
- Al cancelar no se muestra el informe, así que no se ve cuántos mensajes se llegaron a mover.
- Si no se puede conectar, el mensaje de error no indica cuál de los dos brokers ha fallado ni el motivo.
- La migración va mensaje a mensaje, esperando cada confirmación, por lo que es lenta con muchos mensajes o con brokers remotos.

## Tests

```powershell
dotnet test RabbitMessageMigration.slnx
```

Los tests de integración necesitan Docker en marcha.

## Decisiones de diseño

### Vhost de `RabbitSettings`

- **Decisión:** si el `Vhost` es `null` o `""`, se entiende que quien usa la herramienta quiere el vhost por defecto y se usa `"/"`. Si el `Vhost` contiene solo espacios (`" "`), se lanza una `ArgumentException`.
- **Motivo:** dejar el vhost vacío significa "no he indicado ninguno", mientras que escribir solo espacios u otras teclas es, con mucha probabilidad, un error al teclear.
- **Alternativa descartada:** tratar `" "` igual que `""` y usar `"/"`. Ocultaría el error de tecleo y la herramienta, que mueve mensajes, podría moverlos desde o hacia el vhost `"/"` sin que quien la usa lo hubiera pedido.

### Contraseña de `RabbitSettings`

- **Decisión:** al convertir la configuración a texto (`ToString`, interpolación de strings, `Console.WriteLine`), la contraseña no se muestra. La propiedad sigue guardando el valor real, porque RabbitMQ lo necesita para conectar.
- **Motivo:** evitar que la contraseña acabe en pantalla o en un log sin que nadie lo haya querido.
- **Límite conocido:** no protege si alguien lee la propiedad de la contraseña y la imprime directamente.

### Origen y destino de `MigrationRequest`

- **Decisión:** el origen y el destino se consideran el mismo broker cuando coinciden el host, el puerto y el vhost, y en ese caso se lanza una `ArgumentException`. El host se compara sin distinguir mayúsculas; el vhost sí las distingue. El usuario y la contraseña no cuentan.
- **Motivo:**
  - Mover mensajes de una cola a sí misma la vaciaría y la volvería a llenar, con riesgo de perder o duplicar mensajes. Es un error grave y por eso se rechaza antes de empezar.
  - Los nombres de host no distinguen mayúsculas (`LOCALHOST` y `localhost` son la misma máquina), así que compararlos distinguiéndolas dejaría pasar justo el caso peligroso.
  - Los vhost de RabbitMQ sí distinguen mayúsculas (`/Prod` y `/prod` son dos vhosts distintos), así que ignorarlas bloquearía una migración legítima.
  - Las credenciales no cambian el destino real de los mensajes: dos usuarios distintos sobre el mismo host, puerto y vhost siguen apuntando al mismo broker.
- **Alternativa descartada:** comparar los dos `RabbitSettings` con `Equals`. Compara referencias, así que solo detectaría el caso en que se pasa el mismo objeto dos veces.
- **Límite conocido:** no se resuelven alias. `localhost` y `127.0.0.1`, o dos nombres DNS de la misma máquina, se consideran brokers distintos.

### Lista de colas de `MigrationRequest`

- **Decisión:** la lista de colas no puede ser `null` (`ArgumentNullException`), ni estar vacía, ni contener nombres vacíos, en blanco o repetidos (`ArgumentException`). Los nombres se comparan distinguiendo mayúsculas: `queue1` y `QUEUE1` son dos colas distintas. La petición guarda una copia de la lista.
- **Motivo:**
  - Un nombre repetido o en blanco es, con mucha probabilidad, un error al teclear. Rechazarlo avisa al usuario en lugar de ocultarlo.
  - Si se deduplicara en silencio, el usuario no sabría que su lista tenía un error. Si se dejara pasar, la cola se migraría dos veces y el informe mostraría dos entradas.
  - Los nombres de cola de RabbitMQ distinguen mayúsculas, igual que los vhost.
  - Guardar una copia evita que quien creó la lista original pueda cambiar la petición después de validarla.
- **Alternativa descartada:** eliminar los nombres repetidos sin avisar.

### Lectura de los mensajes en origen

- **Decisión:** los mensajes se recibirán de uno en uno en origen o ninguno si está vacío.
- **Motivo:**
  - RabbitMQ no ofrece por AMQP una operación para leer toda la cola de una vez; los mensajes se obtienen uno a uno.
  - Cargar todos en memoria no escala si hay miles.
  - Si algo falla a mitad, con un lote completo habría muchos mensajes ya tomados y pendientes de confirmar, y volver a un estado consistente sería muy difícil.
- **Alternativa descartada:** leer todos los mensajes como un único lote y migrarlos después.

### Migración de cola

- **Decisión:** al realizar el migrado de cola el método que migra recibe el nombre de la cola en cada llamada.
- **Motivo:** si procesamos la migración de colas y no solicitamos el nombre de cada llamada habría que crear una origen y destino distintos por cola, esto generaría ruido.
- **Alternativa descartada:** la opción era copiar las colas sin pasarlas pero esto podría dar problemas si en un futuro se quiere solicitar al usuario que usa la herramienta el poder decidir qué colas quiere migrar.

### Política ante un fallo

- **Decisión:** ante un fallo al migrar un mensaje, se para esa cola. El mensaje que falló se devuelve al origen sin confirmar, los ya movidos permanecen en el destino confirmados en el origen, y los que quedaban no se tocan. El fallo queda reflejado en el resultado de esa cola. Las demás colas continúan.
- **Motivo:**
  - Si se devolviera el mensaje y se siguiera leyendo, el origen lo entregaría otra vez y se entraría en un bucle.
  - Un fallo suele tener una causa que afecta a los siguientes mensajes (por ejemplo, el destino no disponible).
  - Seguir tras un fallo alteraría el orden de los mensajes en el destino.
  - El estado queda predecible y la migración puede reanudarse volviendo a ejecutarla.
- **Alternativa descartada:** continuar con los siguientes mensajes tras un fallo ("mover los que se puedan").
- **Fallo al confirmar en el origen:** la cola se para y el fallo queda en el resultado de esa cola. Ese mensaje no se cuenta como migrado: migrado significa publicado en el destino y confirmado en el origen.
- **Fallo al devolver el mensaje al origen:** si el destino falla y además falla la devolución del mensaje, el resultado conserva los dos errores en un `AggregateException`, primero el del destino y después el de la devolución. Quien muestre el error debe recorrer sus `InnerExceptions`. El mensaje queda sin confirmar en el origen, y RabbitMQ lo devuelve a la cola cuando se cierra el canal.
- **Fallo del origen al contar o recibir:** la cola se para y el fallo queda en el resultado de esa cola. Los mensajes ya migrados siguen contados. No hay nada que devolver, porque el mensaje que falló no llegó a recibirse.
- **Límite conocido:** si el destino confirma el mensaje pero falla la confirmación en el origen, el mensaje queda en ambas colas. El error del resultado avisa de que el último mensaje pudo quedar duplicado.

### Significado de cancelar

- **Decisión:** la cancelación se atiende entre mensajes. Si se cancela antes de empezar, no se lee ni se mueve nada. Si se cancela durante un mensaje, ese mensaje se termina (publicar y confirmar) y después se detiene. Los mensajes ya movidos siguen movidos. La cancelación se señala con `OperationCanceledException`, la convención de .NET.
- **Motivo:** cancelar entre publicar y confirmar dejaría el mensaje duplicado en las dos colas. Terminando el mensaje en curso, cada mensaje queda o en el origen o en el destino.
- **Alternativa descartada:** cancelar de inmediato, incluso en mitad de un mensaje.
- **Cómo se aplica:** el token de cancelación solo llega al origen al contar y al recibir. Publicar, confirmar y devolver un mensaje al origen no lo reciben, ni siquiera la devolución tras un fallo del destino, para que cada mensaje acabe en el origen o en el destino. Si se cancela al contar o al recibir, se lanza `OperationCanceledException` y no se guarda como error en el resultado.
- **Límite conocido:** la cancelación no es instantánea; espera a que acabe el mensaje en curso.
- **Límite conocido:** cualquier `OperationCanceledException` que lance el origen al contar o recibir se trata como una cancelación, aunque no venga del token del usuario.

### Confirmación y devolución de mensajes en el origen

- **Decisión:** el adaptador de RabbitMQ guarda el delivery tag de cada mensaje que entrega, asociado a esa instancia concreta de `ReceivedMessage` (se compara por referencia). Al confirmar o devolver un mensaje busca su tag y lo elimina del registro. Si el mensaje no está registrado (no lo entregó ese adaptador, o ya se confirmó o se devolvió), lanza `InvalidOperationException` sin llamar a RabbitMQ. El Core no conoce el delivery tag.
- **Motivo:**
  - El delivery tag es un concepto de AMQP y solo vale en el canal que entregó el mensaje. Ponerlo en `ReceivedMessage` obligaría a cualquier otro origen a rellenarlo.
  - Comprobado en RabbitMQ 4.4.1: confirmar un tag desconocido, o el mismo tag dos veces, hace que RabbitMQ cierre el canal con `406 PRECONDITION_FAILED`. La llamada de confirmación no lanza excepción; el cierre llega después. Quitar el tag del registro al usarlo evita ese caso y convierte el error en una excepción inmediata.
- **Alternativa descartada:** añadir el delivery tag a `ReceivedMessage`.
- **Límite conocido:** AMQP no responde a una confirmación. Si la conexión se cae justo después de enviarla, no hay forma de saber si RabbitMQ la procesó y el mensaje puede quedar en las dos colas (ver "Política ante un fallo").

### Publicación en el destino

- **Decisión:** se publica en el exchange por defecto (`""`) con el nombre de la cola como routing key, con `mandatory` y confirmaciones del publicador activados, y no se pasa al siguiente mensaje hasta que RabbitMQ confirma el actual. Si RabbitMQ devuelve el mensaje (`312 NO_ROUTE`, porque la cola no existe) o lo rechaza, o si el canal o la conexión se cierran antes de confirmarlo, el envío falla y se aplica la política ante un fallo: el mensaje vuelve al origen y esa cola se detiene. La herramienta no crea colas en el destino.
- **Cómo se aplica:** las confirmaciones se gestionan a mano, con los eventos de retorno, de confirmación y de cierre del canal, sin el seguimiento automático del cliente.
- **Cierre antes de confirmar:** cuando el canal se cierra, la confirmación ya no va a llegar, así que hay que atender el evento de cierre para no esperarla para siempre. Comprobado: al publicar un mensaje mayor que el tamaño máximo del broker (`406 PRECONDITION_FAILED`) y cuando el broker fuerza el cierre de la conexión (`320 CONNECTION_FORCED`), el envío falla.
- **Motivo:**
  - Comprobado en RabbitMQ 4.4.1: publicar en una cola que no existe no da error, ni siquiera con confirmaciones activadas, porque RabbitMQ confirma lo que descarta. Sin `mandatory`, `QueueMigration` daría el mensaje por migrado y lo confirmaría (borraría) en el origen. Con `mandatory`, el mensaje no enrutable vuelve con `312 NO_ROUTE` y el canal sigue abierto.
  - Migrado significa publicado en el destino, y solo la confirmación del publicador lo garantiza.
  - El seguimiento automático del cliente de .NET añade la cabecera `x-dotnet-pub-seq-no` a cada mensaje publicado, y los mensajes migrados llegarían alterados. Como se publica de uno en uno, el retorno de un mensaje siempre llega antes de su confirmación y no hace falta correlacionar nada (comprobado).
- **Alternativa descartada:** crear la cola si no existe. AMQP no permite leer los argumentos de la cola de origen (tipo, TTL, dead-letter...), y la cola creada podría no ser equivalente a la original.
- **Alternativa descartada:** comprobar antes con una declaración pasiva. Solo protege en el instante de la comprobación y, si la cola no existe, RabbitMQ cierra el canal.
- **Alternativa descartada:** el seguimiento automático de confirmaciones del cliente. Es más sencillo, pero altera las cabeceras de los mensajes.
- **Límite conocido:** abrir un canal y esperar la confirmación por cada mensaje hace la migración más lenta, sobre todo con un broker remoto.
- **Límite conocido:** la espera de la confirmación no tiene tiempo máximo. Si el destino bloquea las publicaciones (comprobado con una alarma de memoria), la herramienta espera mientras dure el bloqueo, y la cancelación no la interrumpe porque la publicación no recibe el token (ver "Significado de cancelar").
- **Límite conocido:** si el cierre llega después de que el destino haya recibido el mensaje y antes de su confirmación, el mensaje puede quedar en las dos colas.

### Conexiones y canales

- **Decisión:** una conexión por broker (origen y destino). En el origen, un canal por cola: el adaptador conserva el de la cola en curso y lo sustituye por otro nuevo cuando se le pide otra cola o cuando se ha cerrado por un error. Cada mensaje se confirma o se devuelve siempre por el canal que lo entregó. En el destino, un canal por mensaje, de modo que los eventos de retorno, confirmación y cierre pertenecen a un único envío. La conexión se crea sin reconexión automática: si se pierde, las operaciones fallan y se aplica la política ante un fallo.
- **Motivo:**
  - Comprobado en RabbitMQ 4.4.1: consultar o leer una cola que no existe (`QueueDeclarePassive`, `BasicGet`) hace que RabbitMQ cierre el canal con `404 NOT_FOUND`, y cualquier operación posterior en ese canal lanza `AlreadyClosedException`. Con un canal compartido, una cola inexistente haría fallar a todas las siguientes, y la política ante un fallo dice que las demás colas continúan.
  - También cierran el canal (comprobado) confirmar un delivery tag desconocido y publicar con un `user_id` distinto del usuario conectado; en los dos casos con `406 PRECONDITION_FAILED`.
  - Un canal nuevo sobre la misma conexión funciona con normalidad, así que el error de una cola no obliga a reconectar.
  - Al cerrarse un canal, RabbitMQ devuelve a su cola los mensajes sin confirmar (comprobado: vuelven con `Redelivered` a `true`). Es lo que ya asume la política ante un fallo.
  - El cliente de .NET reconecta por defecto, pero los delivery tags empiezan de nuevo en cada canal. Tras una reconexión silenciosa, confirmar con un tag antiguo podría afectar a otro mensaje y perderlo.
- **Alternativa descartada:** un único canal para toda la migración.
- **Alternativa descartada:** un canal por operación en el origen. El delivery tag solo vale en el canal que entregó el mensaje.

### Propiedades del mensaje

- **Decisión:** al migrar se conservan el cuerpo, las cabeceras, el content type, el message id y si el mensaje es persistente o transitorio. Las cabeceras con valor `null` se descartan. El resto de propiedades de AMQP (`CorrelationId`, `ReplyTo`, `Priority`, `ContentEncoding`, `Expiration`, `Timestamp`, `Type`, `AppId`) todavía no se copian. `UserId` no se copiará.
- **Motivo:**
  - Las cabeceras se copian tal cual, sin convertir los valores. Comprobado en RabbitMQ 4.4.1: los textos llegan como `byte[]` y, al publicarlos de nuevo, vuelven a ser el mismo texto; los enteros, booleanos, decimales y bytes conservan su tipo y su valor.
  - Una cabecera con valor `null` no cabe en `MessageProperties.Headers`, que es un `IDictionary<string, object>`.
  - RabbitMQ cierra el canal (`406 PRECONDITION_FAILED`) si el `user_id` de un mensaje publicado no coincide con el usuario conectado, y copiarlo haría fallar la migración.
- **Límite conocido:** los mensajes que dependan de las propiedades que no se copian (por ejemplo `CorrelationId` o `ReplyTo`) las perderán al migrar.

### Entrada por consola

- **Decisión:** cada dato no válido (host, usuario o contraseña vacíos, puerto fuera de rango, vhost con solo espacios, lista de colas incorrecta) se avisa y se vuelve a preguntar por separado. Que el origen y el destino sean el mismo broker termina el programa. Si la entrada se acaba antes de completar las preguntas, se lanza `EndOfStreamException`.
- **Motivo:** son once preguntas, y perder todas las respuestas por un Enter de más obliga a empezar de nuevo. La excepción al final de la entrada evita que las repeticiones se conviertan en un bucle sin fin.
- **Cómo se aplica:** las reglas de la lista de colas las sigue decidiendo `MigrationRequest`; la consola solo vuelve a preguntar cuando la excepción señala ese parámetro. Las de los datos de conexión se comprueban en la consola y también en `RabbitSettings`.

### Errores y cancelación en la consola

- **Decisión:** `ConsoleMigrationApp` muestra los errores como un mensaje y devuelve un código de salida (ver "Códigos de salida"). Solo se informa de una cancelación cuando la ha pedido quien usa la herramienta; cualquier otra `OperationCanceledException` que llegue hasta la aplicación se muestra como error. Ctrl+C se intercepta a partir del inicio de la migración.
- **Motivo:** un tiempo de espera agotado no es una cancelación voluntaria, y presentarlo como tal ocultaría el fallo. Mientras se contestan las preguntas no hay nada que proteger, así que Ctrl+C cierra el programa como en cualquier consola.
- **Cómo se aplica:** `ConsoleMigrationApp` recibe la migración como una función, para poder probar el flujo sin RabbitMQ. `Program.cs` es el que conecta con los brokers.
