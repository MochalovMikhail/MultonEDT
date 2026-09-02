
// Метод выполняет запрос к внешнему источнику данных
//
// Параметры:
//  <Параметр1>  - <Тип.Вид> - <описание параметра>
//                 <продолжение описания параметра>
//  <Параметр2>  - <Тип.Вид> - <описание параметра>
//                 <продолжение описания параметра>
//
// Возвращаемое значение:
//   <ТаблицаЗначений>   - 
//
Функция ПолучитьТЗWmsПоУстановленнымПараметрам(МенеджерВременныхТаблиц, ИсточникВызова) Экспорт
	
	бУсловиеПоДокументу = Ложь; 
	бУсловиеПоТовару = Ложь;
	сзФильтрПоНомерамДокументов = Новый СписокЗначений;

	Если ТипЗнч(ИсточникВызова)=Тип("Структура") Тогда
		
		НачПериодаДата = ИсточникВызова.НачДатаПериода;
		КонПериодаДата = ИсточникВызова.КонДатаПериода;
		
	Иначе
		Настройки = КомпоновщикНастроек.ПолучитьНастройки();
		
		// 1. получение данных из Пагит за период
		НачПериодаПараметр = Настройки.ПараметрыДанных.НайтиЗначениеПараметра(Новый ПараметрКомпоновкиДанных("НачДатаПериода"));
		Если НачПериодаПараметр <> Неопределено Тогда
			НачПериодаДата = НачПериодаПараметр.Значение.Дата;
		КонецЕсли;
		
		КонПериодаПараметр = Настройки.ПараметрыДанных.НайтиЗначениеПараметра(Новый ПараметрКомпоновкиДанных("КонДатаПериода"));
		Если КонПериодаПараметр <> Неопределено Тогда
			КонПериодаДата = КонПериодаПараметр.Значение.Дата;
		КонецЕсли;  
				
		ФильтрПоНомерамДокументов = Настройки.ПараметрыДанных.НайтиЗначениеПараметра(Новый ПараметрКомпоновкиДанных("docfilter"));
		Если ФильтрПоНомерамДокументов <> Неопределено Тогда
			сзФильтрПоНомерамДокументов = ФильтрПоНомерамДокументов.Значение;
			Если сзФильтрПоНомерамДокументов<>Неопределено И ФильтрПоНомерамДокументов.Использование Тогда			
				бУсловиеПоДокументу = Истина;
			КонецЕсли;
		КонецЕсли;  
		
		ФильтрItemCode = Настройки.ПараметрыДанных.НайтиЗначениеПараметра(Новый ПараметрКомпоновкиДанных("item_code"));
		Если ФильтрItemCode <> Неопределено Тогда
			стрФильтрItemCode = ФильтрItemCode.Значение;
			Если ЗначениеЗаполнено(стрФильтрItemCode) И ФильтрItemCode.Использование Тогда
				бУсловиеПоТовару = Истина;
			КонецЕсли;
		КонецЕсли;
	КонецЕсли; 
	
	Запрос = Новый Запрос;
	Запрос.Текст = 
		"ВЫБРАТЬ
		|	dbo_WmsTables.id КАК idd,
		|	dbo_WmsTables.message_type КАК message_type,
		|	dbo_WmsTables.plant КАК plant,
		|	dbo_WmsTables.sequence_number КАК sequence_number,
		|	dbo_WmsTables.wh_number КАК wh_number,
		|	dbo_WmsTables.origin КАК origin,
		|	dbo_WmsTables.document КАК document,
		|	dbo_WmsTables.ean_code КАК ean_code,
		|	dbo_WmsTables.item_code КАК item_code,
		|	dbo_WmsTables.su_type КАК su_type,
		|	dbo_WmsTables.number_of_cases КАК number_of_cases,
		|	dbo_WmsTables.pallet_number КАК pallet_number,
		|	dbo_WmsTables.best_before_date КАК best_before_date,
		|	dbo_WmsTables.production_date КАК production_date,
		|	dbo_WmsTables.production_line КАК production_line,
		|	dbo_WmsTables.production_time КАК production_time,
		|	dbo_WmsTables.pallet_status КАК pallet_status,
		|	dbo_WmsTables.verification_status КАК verification_status,
		|	dbo_WmsTables.write_date_time КАК write_date_time,
		|	dbo_WmsTables.read_status КАК read_status,
		|	dbo_WmsTables.read_date_time КАК read_date_time,
		|	dbo_WmsTables.day_night КАК day_night,
		|	dbo_WmsTables.pallet_return_status КАК pallet_return_status,
		|	dbo_WmsTables.safe_corners КАК safe_corners
		|ИЗ
		|	ВнешнийИсточникДанных.Pagit_Exchange.Таблица.dbo_WmsTables КАК dbo_WmsTables
		|ГДЕ
		|	dbo_WmsTables.write_date_time МЕЖДУ &НачПериодаПагит И &КонПериодаПагит   
		|	И &docfilters
		|	И &item_code
		|
		|УПОРЯДОЧИТЬ ПО
		|	pallet_number";
	
	Запрос.УстановитьПараметр("НачПериодаПагит", ДатаВремя.ДобавитьКДатеНаСервере(НачПериодаДата,"ДЕНЬ",-7));
	Запрос.УстановитьПараметр("КонПериодаПагит", ДатаВремя.ДобавитьКДатеНаСервере(КонПериодаДата,"ДЕНЬ",7));
	
	Если бУсловиеПоДокументу Тогда
		Запрос.Текст = СтрЗаменить(Запрос.Текст,"&docfilters","dbo_WmsTables.document В (&docfilters)");
		Запрос.УстановитьПараметр("docfilters",сзФильтрПоНомерамДокументов);
	Иначе
		Запрос.Текст = СтрЗаменить(Запрос.Текст,"&docfilters","ИСТИНА");
	КонецЕсли;	
	
  	Если бУсловиеПоТовару Тогда
		Запрос.Текст = СтрЗаменить(Запрос.Текст,"&item_code","(dbo_WmsTables.item_code = &item_code)");
		Запрос.УстановитьПараметр("item_code",стрФильтрItemCode);
	Иначе
		Запрос.Текст = СтрЗаменить(Запрос.Текст,"&item_code","ИСТИНА");
	КонецЕсли;
			
	тзЭтикетки = Запрос.Выполнить().Выгрузить(); 

	Запрос2 = Новый Запрос();
	Запрос2.Текст = "ВЫБРАТЬ
	                |	dbo_WmsTables.idd КАК idd,
	                |	dbo_WmsTables.message_type КАК message_type,
	                |	dbo_WmsTables.plant КАК plant,
	                |	dbo_WmsTables.sequence_number КАК sequence_number,
	                |	dbo_WmsTables.wh_number КАК wh_number,
	                |	dbo_WmsTables.origin КАК origin,
	                |	dbo_WmsTables.document КАК document,
	                |	dbo_WmsTables.ean_code КАК ean_code,
	                |	dbo_WmsTables.item_code КАК item_code,
	                |	dbo_WmsTables.su_type КАК su_type,
	                |	dbo_WmsTables.number_of_cases КАК number_of_cases,
	                |	dbo_WmsTables.pallet_number КАК pallet_number,
	                |	dbo_WmsTables.best_before_date КАК best_before_date,
	                |	dbo_WmsTables.production_date КАК production_date,
	                |	dbo_WmsTables.production_line КАК production_line,
	                |	dbo_WmsTables.production_time КАК production_time,
	                |	dbo_WmsTables.pallet_status КАК pallet_status,
	                |	dbo_WmsTables.verification_status КАК verification_status,
	                |	dbo_WmsTables.write_date_time КАК write_date_time,
	                |	dbo_WmsTables.read_status КАК read_status,
	                |	dbo_WmsTables.read_date_time КАК read_date_time,
	                |	dbo_WmsTables.day_night КАК day_night,
	                |	dbo_WmsTables.pallet_return_status КАК pallet_return_status,
	                |	dbo_WmsTables.safe_corners КАК safe_corners
	                |ПОМЕСТИТЬ WMSTables2
	                |ИЗ
	                |	&dbo_WmsTables КАК dbo_WmsTables";
	Запрос2.МенеджерВременныхТаблиц = МенеджерВременныхТаблиц;
    	
	Запрос2.УстановитьПараметр("dbo_WmsTables", тзЭтикетки);
	резЗапроса = Запрос2.Выполнить();

КонецФункции // ПолучитьТЗWmsПоУстановленнымПараметрам()


Процедура ПриКомпоновкеРезультата(ДокументРезультат, ДанныеРасшифровки, СтандартнаяОбработка)
	
	СтандартнаяОбработка = Ложь;

	// Создаем МВТ
    МенеджерВременныхТаблиц = Новый МенеджерВременныхТаблиц;
	
	ПолучитьТЗWmsПоУстановленнымПараметрам(МенеджерВременныхТаблиц, ЭтотОбъект);	
	
	//КомпоновщикНастроек.Настройки.ПараметрыДанных.УстановитьЗначениеПараметра("ИнформацияОПоследнейПроверке", ПодсказкаОПоследнейПроверке());
	
	НастройкиКД = КомпоновщикНастроек.ПолучитьНастройки();
	КомпоновщикМакета = Новый КомпоновщикМакетаКомпоновкиДанных;
	МакетКомпоновки   = КомпоновщикМакета.Выполнить(СхемаКомпоновкиДанных, НастройкиКД, ДанныеРасшифровки);
	
	ПроцессорКомпоновки = Новый ПроцессорКомпоновкиДанных;
	ПроцессорКомпоновки.Инициализировать(МакетКомпоновки, , ДанныеРасшифровки, Истина,,МенеджерВременныхТаблиц);
	
	ПроцессорВывода = Новый ПроцессорВыводаРезультатаКомпоновкиДанныхВТабличныйДокумент;
	ПроцессорВывода.УстановитьДокумент(ДокументРезультат);
	
	ПроцессорВывода.Вывести(ПроцессорКомпоновки);

КонецПроцедуры
