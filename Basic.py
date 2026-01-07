import asyncio
import google.generativeai as genai
from droidrun import AdbTools, DroidAgent
from llama_index.llms.google_genai import GoogleGenAI

# configure Gemini API (free/basic model)
genai.configure(api_key="AIzaSyA-q5yasLqyyzSZ35FFtziW0Zrbdy-zDWY")

async def run_agent(user_command: str):
    # Load ADB tools
    tools = AdbTools()

    # Use Gemini free/basic model (flash is fastest, fits free tier)
    llm = GoogleGenAI(
    api_key="AIzaSyA-q5yasLqyyzSZ35FFtziW0Zrbdy-zDWY",
    model="gemini-2.0-flash",   # stable + free tier friendly
)

    # Create a DroidAgent with user command
    agent = DroidAgent(
        goal=user_command,
        llm=llm,
        tools=tools
    )

    # Run agent
    result = await agent.run()
    return result


async def chatbot():
    print("🤖 Android Chatbot ready! Type 'exit' to quit.\n")
    while True:
        user_input = input("You: ")
        if user_input.lower() in ["exit", "quit"]:
            break

        result = await run_agent(user_input)

        print(f"✅ Success: {result['success']}")
        if result.get("output"):
            print(f"📱 Device: {result['output']}\n")
        else:
            print("⚠ No output received.\n")


if __name__ == "__main__":
    asyncio.run(chatbot())