mergeInto(LibraryManager.library, {
 SantaDriftConnect: function(urlPtr,receiverPtr) {
  var receiver=UTF8ToString(receiverPtr),url=UTF8ToString(urlPtr);
  if(Module.santaSocket)Module.santaSocket.close();
  var socket=new WebSocket(url);Module.santaSocket=socket;
  socket.onopen=function(){SendMessage(receiver,'ReceiveNetwork','{"op":"connected"}');};
  socket.onmessage=function(event){if(typeof event.data==='string'&&event.data.length<=131072)SendMessage(receiver,'ReceiveNetwork',event.data);};
  socket.onclose=function(){if(Module.santaSocket===socket)SendMessage(receiver,'ReceiveNetwork','{"op":"closed"}');};
  socket.onerror=function(){socket.close();};
 },
 SantaDriftSend: function(pointer){var s=Module.santaSocket;if(s&&s.readyState===1&&s.bufferedAmount<524288)s.send(UTF8ToString(pointer));},
 SantaDriftDisconnect: function(){var s=Module.santaSocket;Module.santaSocket=null;if(s)s.close();}
});
