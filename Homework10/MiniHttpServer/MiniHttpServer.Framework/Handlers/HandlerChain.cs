namespace MiniHttpServer.Framework.Handlers;

/// <summary>Вспомогательный класс для сборки цепочки обработчиков.</summary>
public static class HandlerChain
{
    /// <summary>Связывает обработчики в указанном порядке и возвращает первый.</summary>
    public static RequestHandler Create(params RequestHandler[] handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);

        if (handlers.Length == 0)
        {
            throw new ArgumentException("Цепочка должна содержать хотя бы один обработчик.", nameof(handlers));
        }

        for (int i = 0; i < handlers.Length - 1; i++)
        {
            handlers[i].SetNext(handlers[i + 1]);
        }

        return handlers[0];
    }
}
